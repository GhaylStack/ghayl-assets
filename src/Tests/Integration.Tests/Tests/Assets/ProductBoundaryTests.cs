using GhaylAssets.Modules.Assets.Contracts.Authorization;
using GhaylAssets.Modules.Assets.Data;
using GhaylAssets.Modules.Organizations.Contracts;
using System.IdentityModel.Tokens.Jwt;
using GhaylAssets.Framework.Eventing.Abstractions;
using GhaylAssets.Framework.Eventing.Outbox;
using GhaylAssets.Framework.Eventing.Persistence;
using GhaylAssets.Modules.Assets.Contracts.v1;
using GhaylAssets.Modules.Assets.Features.v1;
using GhaylAssets.Modules.Notifications.Data;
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
        var responses = await Task.WhenAll(
            IssueAsync(first, ownRoute, workerA), IssueAsync(reloaded, ownRoute, workerB));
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
        using var journal = JsonDocument.Parse(await first.GetStringAsync(ownRoute + "&historyId=" + id));
        var entries = journal.RootElement.GetProperty("items");
        entries.GetArrayLength().ShouldBe(7);
        var completion = entries[0].GetProperty("movement");
        completion.GetProperty("due").GetString().ShouldBe("2020-01-01");
        completion.GetProperty("serviceType").GetString().ShouldBe("corrective");
        completion.GetProperty("technician").GetGuid().ShouldBe(entries[1].GetProperty("movement").GetProperty("actor").GetGuid());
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

    [Fact]
    public async Task ServicePlanAndInboxAreIdempotentAndImpersonationCannotWrite()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenantId = $"plan-{Guid.NewGuid():N}"[..13];
        using var admin = await ProvisionAsync(root, tenantId);
        var userId = Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(
            admin.DefaultRequestHeaders.Authorization!.Parameter!).Subject);
        var unit = await UnitAsync(admin, await TypeAsync(admin));
        await PostIdAsync(admin, $"units/{unit}/memberships", new { id = unit, userId,
            validFromUtc = DateTimeOffset.UtcNow.AddDays(-1), isPrimary = false });
        var route = $"{Route}?unitId={unit}";
        using var delegated = await root.PostAsJsonAsync($"{TestConstants.IdentityBasePath}/impersonation/start",
            new { targetUserId = userId.ToString(), targetTenantId = tenantId, reason = "Check asset access", durationMinutes = 15 });
        delegated.EnsureSuccessStatusCode();
        using var token = JsonDocument.Parse(await delegated.Content.ReadAsStringAsync());
        using var acting = factory.CreateClient();
        acting.DefaultRequestHeaders.Add("tenant", tenantId);
        acting.DefaultRequestHeaders.Authorization = new("Bearer", token.RootElement.GetProperty("accessToken").GetString());
        using var forbidden = await acting.PostAsJsonAsync(route, NewRecord("Denied"));
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var created = await admin.PostAsJsonAsync(route, NewRecord("Printer"));
        created.EnsureSuccessStatusCode();
        var operationId = Guid.NewGuid();
        var plan = new { code = "P1", version = 1, action = "plan", intervalDays = 30, due = "2026-06-10", operationId };
        using var scheduled = await admin.PostAsJsonAsync(route, plan);
        scheduled.EnsureSuccessStatusCode();
        using var retry = await admin.PostAsJsonAsync(route, plan);
        retry.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var scanner = services.GetRequiredService<ServicePlanScanner>();
        (await scanner.ScanAsync()).ShouldBe(1);
        (await scanner.ScanAsync()).ShouldBe(0);
        var row = await services.GetRequiredService<EventingDbContext>().Set<OutboxMessage>()
            .SingleAsync(x => x.TenantId == tenantId && x.Type.Contains(nameof(ServiceDue)));
        var message = (ServiceDue)services.GetRequiredService<IEventSerializer>().Deserialize(row.Payload, row.Type)!;
        var bus = factory.Services.GetRequiredService<IEventBus>();
        await bus.PublishAsync(message);
        await bus.PublishAsync(message);
        (await services.GetRequiredService<NotificationsDbContext>().Notifications.CountAsync(x => x.Id == message.Id)).ShouldBe(1);
        using var result = JsonDocument.Parse(await admin.GetStringAsync(route + "&filter=due"));
        var asset = result.RootElement.GetProperty("items")[0];
        asset.GetProperty("version").GetInt32().ShouldBe(3);
        asset.GetProperty("data").GetProperty("serviceType").GetString().ShouldBe("preventive");
    }

    [Fact]
    public async Task DisabledPlannerWithLiveGrantsCannotScheduleOrReceiveReminders()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenantId = $"idle-{Guid.NewGuid():N}"[..13];
        using var admin = await ProvisionAsync(root, tenantId);
        var planner = Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(
            admin.DefaultRequestHeaders.Authorization!.Parameter!).Subject);
        var unit = await UnitAsync(admin, await TypeAsync(admin));
        await PostIdAsync(admin, $"units/{unit}/memberships", new { id = unit, userId = planner,
            validFromUtc = DateTimeOffset.UtcNow.AddDays(-1), isPrimary = false });
        var route = $"{Route}?unitId={unit}";
        using var created = await admin.PostAsJsonAsync(route, NewRecord("Printer"));
        created.EnsureSuccessStatusCode();
        using var plan = await admin.PostAsJsonAsync(route,
            new { code = "P1", version = 1, action = "plan", intervalDays = 30, due = "2026-06-10" });
        plan.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var users = services.GetRequiredService<UserManager<GhaylUser>>();
        var account = (await users.FindByIdAsync(planner.ToString()))!;
        account.IsActive = false;
        (await users.UpdateAsync(account)).Succeeded.ShouldBeTrue();
        var duty = services.GetRequiredService<IOrganizationDuty>();
        (await duty.IsEligibleAsync(tenantId, planner, unit, AssetsPermissions.View)).ShouldBeTrue();
        (await duty.IsEligibleAsync(tenantId, planner, unit, AssetsPermissions.Manage)).ShouldBeTrue();
        (await services.GetRequiredService<ServicePlanScanner>().ScanAsync()).ShouldBe(0);
        (await services.GetRequiredService<EventingDbContext>().Set<OutboxMessage>()
            .AnyAsync(x => x.TenantId == tenantId && x.Type.Contains(nameof(ServiceDue)))).ShouldBeFalse();

        // Simulate a delayed event created before deactivation.
        var delayed = new ServiceDue(Guid.NewGuid(), DateTime.UtcNow, tenantId, Guid.NewGuid().ToString(),
            "Assets", unit, planner, new DateOnly(2026, 6, 10));
        await factory.Services.GetRequiredService<IEventBus>().PublishAsync(delayed);
        (await services.GetRequiredService<NotificationsDbContext>().Notifications
            .AnyAsync(x => x.Id == delayed.Id)).ShouldBeFalse();
        account.IsActive = true;
        (await users.UpdateAsync(account)).Succeeded.ShouldBeTrue();
        using var state = JsonDocument.Parse(await admin.GetStringAsync(route));
        var asset = state.RootElement.GetProperty("items")[0];
        asset.GetProperty("version").GetInt32().ShouldBe(2);
        asset.GetProperty("data").GetProperty("status").GetString().ShouldBe("ready");
    }

    [Theory]
    [InlineData("retire")]
    [InlineData("transfer")]
    public async Task WaitingScanRechecksVersionAfterConcurrentChange(string action)
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenantId = $"scan-{Guid.NewGuid():N}"[..13];
        using var admin = await ProvisionAsync(root, tenantId);
        var unit = await UnitAsync(admin, await TypeAsync(admin));
        var route = $"{Route}?unitId={unit}";
        using var created = await admin.PostAsJsonAsync(route, NewRecord("Device"));
        created.EnsureSuccessStatusCode();
        var version = 1;
        var detail = "Retire device";
        if (action == "transfer")
        {
            var (from, first) = await MemberAsync(admin, tenantId, unit);
            using var firstClient = first;
            var (to, second) = await MemberAsync(admin, tenantId, unit);
            using var secondClient = second;
            using var issued = await IssueAsync(admin, route, from);
            issued.EnsureSuccessStatusCode();
            version++;
            detail = to;
        }

        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var db = services.GetRequiredService<AssetsDbContext>();
        var round = Guid.NewGuid();
        await using var blocker = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""
            SELECT 1 FROM assets."Records" WHERE "TenantId"={tenantId} AND "UnitId"={unit} AND "Code"='P1' FOR UPDATE
            """);
        await VerifyQueuedScanAsync(admin, db, route, round, version, action, detail);
        (await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*)::int AS "Value" FROM assets."Observations"
            WHERE "TenantId"={tenantId} AND "UnitId"={unit} AND "RoundId"={round}
            """).SingleAsync()).ShouldBe(0);
    }

    private static async Task VerifyQueuedScanAsync(HttpClient client, AssetsDbContext db, string route,
        Guid round, int version, string action, string detail)
    {
        var change = client.PostAsJsonAsync(route, new { code = "P1", version, action, text = detail });
        Task<HttpResponseMessage>? scan = null;
        try
        {
            await WaitForBlockedWritersAsync(db, 1);
            scan = client.PostAsJsonAsync(route + "&round=" + round,
                new { code = "P1", version, action = "scan", location = "Store" });
            await WaitForBlockedWritersAsync(db, 2);
        }
        finally
        {
            await db.Database.CurrentTransaction!.CommitAsync();
            using var changed = await change;
            using var scanned = scan is null ? null : await scan;
            changed.StatusCode.ShouldBe(HttpStatusCode.OK);
            scanned?.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
    }

    private static async Task WaitForBlockedWritersAsync(AssetsDbContext db, int expected)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        while (true)
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_stat_clear_snapshot()", limit.Token);
            int blocked = await db.Database.SqlQueryRaw<int>("""
                SELECT COUNT(*)::int AS "Value" FROM pg_stat_activity
                WHERE datname = current_database() AND wait_event_type = 'Lock'
                  AND query LIKE '%assets."Records"%' AND query LIKE '%FOR UPDATE%'
                """).SingleAsync(limit.Token);
            if (blocked >= expected) return;
            await Task.Delay(25, limit.Token);
        }
    }

    private static Task<HttpResponseMessage> IssueAsync(HttpClient client, string route, string worker) =>
        client.PostAsJsonAsync(route, new { code = "P1", version = 1, action = "issue", text = worker });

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
