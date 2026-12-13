using static Integration.Tests.Infrastructure.OrganizationScenario;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylAssets.Framework.Shared.Multitenancy;
using GhaylAssets.Modules.Identity.Domain;
using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using System.Text.Json;

namespace Integration.Tests.Tests.Assets;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class ProductBoundaryTests(GhaylWebApplicationFactory factory)
{
    private const string Route = "/api/v1/assets/records";
    private readonly AuthHelper _auth = new(factory);

    [Fact]
    public async Task AnonymousCannotReadOrWrite()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        await AssertDeniedAsync(client, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TenantAndRoleBoundariesPersistAcrossRequests()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        await AssertDeniedAsync(root, HttpStatusCode.Forbidden);
        string suffix = Guid.NewGuid().ToString("N")[..8];
        string tenantId = $"first-{suffix}";
        using var first = await ProvisionAsync(root, tenantId);
        using var second = await ProvisionAsync(root, $"other-{suffix}");
        var unit = await UnitAsync(first, await TypeAsync(first));
        var (workerA, basicClient) = await MemberAsync(first, tenantId, unit);
        using var basic = basicClient;
        var (workerB, secondClient) = await MemberAsync(first, tenantId, unit);
        using var memberB = secondClient;

        var type = await TypeAsync(first);
        var ownRoute = $"{Route}?unitId={unit}";
        var sibling = $"{Route}?unitId={await UnitAsync(first, type)}";
        var otherRoute = $"{Route}?unitId={await UnitAsync(second, await TypeAsync(second))}";
        using var created = await first.PostAsJsonAsync(ownRoute, NewRecord("Muscat"));
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var cross = await second.GetAsync(ownRoute);
        cross.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var duplicate = await first.PostAsJsonAsync(ownRoute,
            new { code = " p1 ", version = 0, action = "register", text = "Duplicate", location = "Store" });
        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var separate = await first.PostAsJsonAsync(sibling, NewRecord("Sibling"));
        separate.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await first.GetStringAsync(ownRoute)).ShouldNotContain("Sibling");
        await AssertDeniedAsync(basic, HttpStatusCode.Forbidden);
        using var foreign = JsonDocument.Parse(await second.GetStringAsync(otherRoute));
        foreign.RootElement.GetProperty("items").GetArrayLength().ShouldBe(0);

        using var foreignWrite = await second.PostAsJsonAsync(otherRoute, new { code = "P1", version = 1, action = "issue", text = "Foreign" });
        foreignWrite.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var sameCode = await second.PostAsJsonAsync(otherRoute, NewRecord("Dhofar"));
        sameCode.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var reloaded = await _auth.CreateAuthenticatedClientAsync(
            $"{tenantId}-admin@tenant.com", TestConstants.DefaultPassword, tenantId);
        var own = await reloaded.GetStringAsync(ownRoute);
        own.ShouldContain("Muscat");
        own.ShouldNotContain("Dhofar");
        var other = await second.GetStringAsync(otherRoute);
        other.ShouldContain("Dhofar");
        other.ShouldNotContain("Muscat");
        using var invalid = await first.PostAsJsonAsync(ownRoute,
            new { code = "P1", version = 1, action = "issue", text = Guid.NewGuid() });
        invalid.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var left = first.PostAsJsonAsync(ownRoute, new { code = "P1", version = 1, action = "issue", text = workerA });
        var right = reloaded.PostAsJsonAsync(ownRoute, new { code = "P1", version = 1, action = "issue", text = workerB });
        var responses = await Task.WhenAll(left, right);
        using var responseA = responses[0];
        using var responseB = responses[1];
        responses.Count(x => x.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        responses.Count(x => x.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        using var state = JsonDocument.Parse(await first.GetStringAsync(ownRoute));
        var asset = state.RootElement.GetProperty("items")[0];
        asset.GetProperty("version").GetInt32().ShouldBe(2);
        asset.GetProperty("data").GetProperty("holder").GetString()
            .ShouldBe(responseA.IsSuccessStatusCode ? workerA : workerB);
        var id = asset.GetProperty("id").GetGuid();
        using var history = JsonDocument.Parse(await first.GetStringAsync(ownRoute + "&historyId=" + id));
        history.RootElement.GetProperty("items").GetArrayLength().ShouldBe(2);
        var successor = responseA.IsSuccessStatusCode ? workerB : workerA;
        async Task SaveAsync(int version, string action, string? text = null, string? due = null,
            HttpStatusCode expected = HttpStatusCode.OK)
        {
            using var result = await first.PostAsJsonAsync(ownRoute, new { code = "P1", version, action, text, due });
            result.StatusCode.ShouldBe(expected);
        }
        await SaveAsync(2, "transfer", successor);
        await SaveAsync(3, "corrective", "Screen", "2020-01-01");
        (await first.GetStringAsync(ownRoute + "&filter=due")).ShouldContain(successor);
        await SaveAsync(4, "intake", expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(4, "checkin");
        await SaveAsync(5, "intake");
        await SaveAsync(6, "finish", "Repaired");
        await SaveAsync(6, "finish", "Repaired", expected: HttpStatusCode.Conflict);
        (await first.GetStringAsync(ownRoute + "&filter=due")).ShouldNotContain("P1");
        var round = Guid.NewGuid();
        var scan = new { code = "P1", version = 7, action = "scan", location = "Other" };
        using var scanned = await first.PostAsJsonAsync(ownRoute + "&round=" + round, scan);
        scanned.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var twice = await first.PostAsJsonAsync(ownRoute + "&round=" + round, scan);
        twice.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await first.GetStringAsync(ownRoute + "&round=" + round)).ShouldContain("Other");
        (await first.GetStringAsync(ownRoute + "&search=" + id)).ShouldContain("Repaired");
        (await first.GetStringAsync(sibling + "&search=" + id)).ShouldNotContain("Repaired");
    }

    private static object NewRecord(string label) => new
    {
        code = "P1", version = 0, action = "register", text = label, location = "Workshop"
    };

    private static async Task AssertDeniedAsync(HttpClient client, HttpStatusCode status)
    {
        using var read = await client.GetAsync(Route);
        read.StatusCode.ShouldBe(status);
        using var write = await client.PostAsJsonAsync(Route, NewRecord("Restricted"));
        write.StatusCode.ShouldBe(status);
    }

    private async Task<(string, HttpClient)> MemberAsync(HttpClient admin, string tenantId, Guid unit)
    {
        string name = "member" + Guid.NewGuid().ToString("N")[..10];
        string email = $"{name}@example.com";
        using var registration = await admin.PostAsJsonAsync($"{TestConstants.IdentityBasePath}/register",
            new
            {
                firstName = name, lastName = "Member", userName = name, email,
                password = TestConstants.DefaultPassword, confirmPassword = TestConstants.DefaultPassword
            });
        registration.EnsureSuccessStatusCode();
        using var scope = factory.Services.CreateScope();
        var tenant = await scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        scope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext =
            new MultiTenantContext<AppTenantInfo>(tenant);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<GhaylUser>>();
        var member = await users.FindByEmailAsync(email);
        member!.EmailConfirmed = true;
        (await users.UpdateAsync(member)).Succeeded.ShouldBeTrue();
        await PostIdAsync(admin, $"units/{unit}/memberships", new { id = unit, userId = Guid.Parse(member.Id),
            isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        return (member.Id, await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId));
    }

    private async Task<HttpClient> ProvisionAsync(HttpClient root, string tenantId)
    {
        string email = $"{tenantId}-admin@tenant.com";
        using var result = await root.PostAsJsonAsync(TestConstants.TenantsBasePath, new
        {
            id = tenantId, name = $"Tenant {tenantId}", connectionString = (string?)null,
            adminEmail = email, adminPassword = TestConstants.DefaultPassword, issuer = $"{tenantId}.issuer"
        });
        result.StatusCode.ShouldBe(HttpStatusCode.Created);
        await TenantProvisioningWait.WaitForProvisioningAsync(root, tenantId);
        return await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId);
    }
}
