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
using System.Security.Claims;
using GhaylAssets.Framework.Shared.Constants;

namespace Integration.Tests.Tests.Assets;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class ProductBoundaryTests(GhaylWebApplicationFactory factory)
{
    private const string Route = "/api/v1/assets/records";
    private readonly AuthHelper _auth = new(factory);

    [Fact]
    public async Task MaintenanceLinesAreUnitScopedDeduplicatedAndRedactedForViewers()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        var tenant = $"cost-{Guid.NewGuid():N}"[..13];
        using var admin = await ProvisionAsync(root, tenant);
        var type = await TypeAsync(admin);
        var unit = await UnitAsync(admin, type);
        var sibling = await UnitAsync(admin, type);
        var route = $"{Route}?unitId={unit}";
        var (userId, client) = await MemberAsync(admin, tenant, unit, operatorRole: true);
        using var viewer = client;
        await PostIdAsync(admin, $"units/{unit}/grants", new { id = unit, userId, permission = AssetsPermissions.View,
            includeDescendants = false, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        using var created = await admin.PostAsJsonAsync(route, NewRecord("Device"));
        created.EnsureSuccessStatusCode();
        using var scheduled = await admin.PostAsJsonAsync(route,
            new { code = "P1", version = 1, action = "corrective", due = "2026-06-09", text = "Battery" });
        scheduled.EnsureSuccessStatusCode();
        using var intake = await admin.PostAsJsonAsync(route, new { code = "P1", version = 2, action = "intake" });
        intake.EnsureSuccessStatusCode();
        var line = new ServiceCharge("BAT-1", "INV-42-1", "piece", 2, 1.125m, "OMR");
        var cmd = new Change("P1", 3, "charge", Charge: line);
        using var forbidden = await viewer.PostAsJsonAsync(route, cmd);
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var posted = await admin.PostAsJsonAsync(route, cmd);
        posted.EnsureSuccessStatusCode();
        using var duplicate = await admin.PostAsJsonAsync(route,
            cmd with { Version = 4, Charge = line with { SourceLine = " inv-42-1 " } });
        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var records = await viewer.GetStringAsync(route);
        records.ShouldNotContain("INV-42-1");
        using var response = JsonDocument.Parse(records);
        var id = response.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();
        var history = route + "&historyId=" + id;
        (await admin.GetStringAsync(history)).ShouldContain("INV-42-1");
        (await viewer.GetStringAsync(history)).ShouldNotContain("INV-42-1");
        var report = route + "&reportId=" + id;
        (await viewer.GetStringAsync(report)).ShouldNotContain("OMR");
        using var wrongUnit = await admin.GetAsync($"{Route}?unitId={sibling}&reportId={id}");
        wrongUnit.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var finished = await admin.PostAsJsonAsync(route, new { code = "P1", version = 4, action = "finish", text = "Replaced" });
        finished.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await admin.GetStringAsync(report));
        result.RootElement.GetProperty("complete").GetBoolean().ShouldBeTrue();
        result.RootElement.GetProperty("chargeCount").GetInt32().ShouldBe(1);
        result.RootElement.GetProperty("totals").GetProperty("OMR").GetDecimal().ShouldBe(2.25m);
        result.RootElement.GetProperty("intervals")[0].GetProperty("kind").GetString().ShouldBe("workshop");
    }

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
        var siblingUnit = await UnitAsync(first, type);
        var sibling = $"{Route}?unitId={siblingUnit}";
        var (outsider, siblingClient) = await MemberAsync(first, tenantId, siblingUnit);
        using var siblingMember = siblingClient;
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
        var operationId = Guid.NewGuid();
        var alternateId = Guid.NewGuid();
        var responses = await Task.WhenAll(
            IssueAsync(first, ownRoute, workerA, operationId), IssueAsync(reloaded, ownRoute, workerB, alternateId));
        using var responseA = responses[0];
        using var responseB = responses[1];
        responses.Count(x => x.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        responses.Count(x => x.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        using var state = JsonDocument.Parse(await first.GetStringAsync(ownRoute));
        var asset = state.RootElement.GetProperty("items")[0];
        asset.GetProperty("version").GetInt32().ShouldBe(2);
        asset.GetProperty("data").GetProperty("holder").GetString()
            .ShouldBe(responseA.IsSuccessStatusCode ? workerA : workerB);
        var winningId = responseA.IsSuccessStatusCode ? operationId : alternateId;
        using var replay = await IssueAsync(first, ownRoute, responseA.IsSuccessStatusCode ? workerA : workerB, winningId);
        replay.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var id = asset.GetProperty("id").GetGuid();
        using var history = JsonDocument.Parse(await first.GetStringAsync(ownRoute + "&historyId=" + id));
        history.RootElement.GetProperty("items").GetArrayLength().ShouldBe(2);
        history.RootElement.GetProperty("items")[0].GetProperty("operationId").GetGuid().ShouldBe(winningId);
        var successor = responseA.IsSuccessStatusCode ? workerB : workerA;
        async Task SaveAsync(int version, string action, string? text = null, string? due = null,
            HttpStatusCode expected = HttpStatusCode.OK)
        {
            using var result = await first.PostAsJsonAsync(ownRoute, new { code = "P1", version, action, text, due });
            result.StatusCode.ShouldBe(expected);
        }
        var holder = responseA.IsSuccessStatusCode ? workerA : workerB;
        await SaveAsync(2, "transfer", holder, expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(2, "transfer", outsider, expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(2, "retire", "Held", expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(2, "transfer", successor);
        await SaveAsync(3, "corrective", "Screen", "2020-01-01");
        (await first.GetStringAsync(ownRoute + "&filter=due")).ShouldContain(successor);
        await SaveAsync(4, "intake", expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(4, "checkin");
        await SaveAsync(5, "intake");
        await SaveAsync(6, "transfer", holder, expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(6, "issue", holder, expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(6, "finish", " ", expected: HttpStatusCode.UnprocessableEntity);
        await SaveAsync(6, "finish", "Repaired");
        await SaveAsync(6, "finish", "Repaired", expected: HttpStatusCode.Conflict);
        using var forbiddenHistory = await second.GetAsync(ownRoute + "&historyId=" + id);
        forbiddenHistory.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var invalidMove = await first.PostAsJsonAsync(ownRoute, new { code = "P1", version = 7, action = "move", location = "Bad\0site" });
        invalidMove.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        using var invalidCategory = await first.GetAsync(ownRoute + "&category=Bad%00filter");
        invalidCategory.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var journal = JsonDocument.Parse(await first.GetStringAsync(ownRoute + "&historyId=" + id));
        var entries = journal.RootElement.GetProperty("items");
        entries.GetArrayLength().ShouldBe(7);
        var transfer = entries[4].GetProperty("movement");
        transfer.GetProperty("previousHolder").GetString().ShouldBe(holder);
        transfer.GetProperty("holder").GetString().ShouldBe(successor);
        transfer.GetProperty("location").GetString().ShouldBe("Workshop");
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
        var scoped = ownRoute + "&round=" + round;
        (await first.GetStringAsync(scoped + "&stocktake=mismatch")).ShouldContain("Other");
        (await first.GetStringAsync(scoped + "&stocktake=unscanned")).ShouldNotContain("Repaired");
        (await first.GetStringAsync(scoped + "&stocktake=matched")).ShouldNotContain("Repaired");
        (await first.GetStringAsync(scoped + "&stocktake=mismatch&location=Other")).ShouldNotContain("Repaired");
        (await first.GetStringAsync(sibling + "&round=" + round + "&stocktake=mismatch")).ShouldNotContain("Other");
        using var forbiddenRound = await second.GetAsync(scoped + "&stocktake=mismatch");
        forbiddenRound.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var invalidRound = await first.GetAsync(ownRoute + "&stocktake=matched");
        invalidRound.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var invalidMode = await first.GetAsync(scoped + "&stocktake=unknown");
        invalidMode.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var nextRound = ownRoute + "&round=" + Guid.NewGuid();
        (await first.GetStringAsync(nextRound + "&stocktake=unscanned")).ShouldContain("Repaired");
        using var matched = await first.PostAsJsonAsync(nextRound, scan with { location = "Workshop" });
        matched.EnsureSuccessStatusCode();
        (await first.GetStringAsync(nextRound + "&stocktake=matched")).ShouldContain("Repaired");
        (await first.GetStringAsync(nextRound + "&stocktake=mismatch")).ShouldNotContain("Repaired");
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
        using var repair = await admin.PostAsJsonAsync(route, new { code = "R1", action = "register", version = 0, text = "Phone", location = "Shop" });
        repair.EnsureSuccessStatusCode();
        using var correction = await admin.PostAsJsonAsync(route, new { code = "R1", action = "corrective", version = 1, due = "2026-06-08", text = "Repair" });
        correction.EnsureSuccessStatusCode();
        using var recurrence = await admin.PostAsJsonAsync(route, new { code = "R1", action = "plan", version = 2, intervalDays = 10, due = "2026-06-09" });
        recurrence.EnsureSuccessStatusCode();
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
        var items = result.RootElement.GetProperty("items");
        items.GetArrayLength().ShouldBe(2);
        items[1].GetProperty("data").GetProperty("serviceType").GetString().ShouldBe("corrective");
        items[1].GetProperty("version").GetInt32().ShouldBe(3);
        var asset = items[0];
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

        var (activeMember, activeClient) = await MemberAsync(admin, tenantId, unit, operatorRole: true);
        using var custodian = activeClient;
        foreach (var permission in new[] { AssetsPermissions.View, AssetsPermissions.Manage })
            await PostIdAsync(admin, $"units/{unit}/grants", new { id = unit, userId = activeMember, permission,
                includeDescendants = false, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var users = services.GetRequiredService<UserManager<GhaylUser>>();
        var account = (await users.FindByIdAsync(planner.ToString()))!;
        account.IsActive = false;
        (await users.UpdateAsync(account)).Succeeded.ShouldBeTrue();
        using var disabledHolder = await custodian.PostAsJsonAsync(route,
            new { code = "P1", version = 2, action = "issue", text = planner });
        disabledHolder.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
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

    [Fact]
    public async Task RevokingUnitAccessBeforeQueuedScanPreventsObservationAndHistoryAccess()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenantId = $"stop-{Guid.NewGuid():N}"[..13];
        using var admin = await ProvisionAsync(root, tenantId);
        var unit = await UnitAsync(admin, await TypeAsync(admin));
        var (userId, operatorClient) = await MemberAsync(admin, tenantId, unit, operatorRole: true);
        using var worker = operatorClient;
        var route = $"{Route}?unitId={unit}";
        using var created = await admin.PostAsJsonAsync(route, NewRecord("Camera"));
        created.EnsureSuccessStatusCode();
        async Task<Guid> GrantAsync(string permission) => await PostIdAsync(admin, $"units/{unit}/grants",
            new { id = unit, userId, permission, includeDescendants = false, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        var grant = await GrantAsync(AssetsPermissions.View);
        await GrantAsync(AssetsPermissions.Manage);
        using var visible = JsonDocument.Parse(await worker.GetStringAsync(route));
        var label = visible.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();
        var round = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var db = services.GetRequiredService<AssetsDbContext>();
        await using var blocker = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({tenantId}, 4104))");
        await VerifyRevokedScanAsync(admin, worker, db, unit, grant, route, round);
        using var denied = await worker.GetAsync(route + "&historyId=" + label);
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var hidden = await worker.GetAsync(route + "&search=" + label);
        hidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*)::int AS "Value" FROM assets."Observations"
            WHERE "TenantId"={tenantId} AND "UnitId"={unit} AND "RoundId"={round}
            """).SingleAsync()).ShouldBe(0);
    }

    private static async Task VerifyRevokedScanAsync(HttpClient admin, HttpClient worker, AssetsDbContext db,
        Guid unit, Guid grant, string route, Guid round)
    {
        var revoke = admin.PostAsync($"/api/v1/organizations/units/{unit}/grants/{grant}/revoke", null);
        Task<HttpResponseMessage>? scan = null;
        try
        {
            await WaitForBlockedWritersAsync(db, 1, advisory: true);
            scan = worker.PostAsJsonAsync(route + "&round=" + round,
                new { code = "P1", version = 1, action = "scan", location = "Workshop" });
            await WaitForBlockedWritersAsync(db, 2, advisory: true);
        }
        finally
        {
            await db.Database.CurrentTransaction!.CommitAsync();
            using var revoked = await revoke;
            using var scanned = scan is null ? null : await scan;
            revoked.EnsureSuccessStatusCode();
            scanned?.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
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

    private static async Task WaitForBlockedWritersAsync(AssetsDbContext db, int expected, bool advisory = false)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        while (true)
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_stat_clear_snapshot()", limit.Token);
            int blocked = await db.Database.SqlQueryRaw<int>(advisory ? """
                SELECT COUNT(*)::int AS "Value" FROM pg_stat_activity
                WHERE datname = current_database() AND wait_event_type = 'Lock' AND wait_event = 'advisory'
                  AND query LIKE '%hashtextextended%' AND query LIKE '%4104%'
                """ : """
                SELECT COUNT(*)::int AS "Value" FROM pg_stat_activity
                WHERE datname = current_database() AND wait_event_type = 'Lock'
                  AND query LIKE '%assets."Records"%' AND query LIKE '%FOR UPDATE%'
                """).SingleAsync(limit.Token);
            if (blocked >= expected) return;
            await Task.Delay(25, limit.Token);
        }
    }

    private static Task<HttpResponseMessage> IssueAsync(HttpClient client, string route, string worker, Guid? operationId = null) =>
        client.PostAsJsonAsync(route, new { code = "P1", version = 1, action = "issue", text = worker, operationId });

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

    private async Task<(string, HttpClient)> MemberAsync(HttpClient admin, string tenantId, Guid unit, bool operatorRole = false)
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
        if (operatorRole)
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<GhaylRole>>();
            var role = new GhaylRole("operator-" + name);
            (await roles.CreateAsync(role)).Succeeded.ShouldBeTrue();
            foreach (var permission in new[] { AssetsPermissions.View, AssetsPermissions.Manage })
                (await roles.AddClaimAsync(role, new Claim(ClaimConstants.Permission, permission))).Succeeded.ShouldBeTrue();
            (await users.AddToRoleAsync(member, role.Name!)).Succeeded.ShouldBeTrue();
        }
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
