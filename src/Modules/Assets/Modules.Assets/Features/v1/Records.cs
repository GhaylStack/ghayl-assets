using GhaylAssets.Modules.Identity.Contracts.Services;
using GhaylAssets.Modules.Organizations.Contracts;
using GhaylAssets.Modules.Assets.Contracts.Authorization;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Finbuckle.MultiTenant.Abstractions;
using GhaylAssets.Framework.Core.Context;
using GhaylAssets.Framework.Shared.Constants;
using GhaylAssets.Framework.Shared.Multitenancy;
using GhaylAssets.Modules.Assets.Contracts.v1;
using GhaylAssets.Modules.Assets.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GhaylAssets.Modules.Assets.Features.v1;

internal static class Records
{
    internal static bool Allowed(string? tenant, string? claim, Guid actor) =>
        actor != Guid.Empty && !string.IsNullOrWhiteSpace(tenant) &&
        string.Equals(tenant, claim, StringComparison.Ordinal) &&
        !string.Equals(tenant, "root", StringComparison.OrdinalIgnoreCase);

    internal static Document Read(Entry entry) =>
        JsonSerializer.Deserialize<Document>(entry.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidDataException();

    internal static async Task<IResult> UnitsAsync(IOrganizationParticipants organizations, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, CancellationToken ct)
    {
        if (!Allowed(accessor.MultiTenantContext.TenantInfo?.Id, user.GetTenant(), user.GetUserId()))
            return Results.Forbid();
        return Results.Ok(await organizations.ListActiveUnitsAsync(AssetsPermissions.View, ct).ConfigureAwait(false));
    }

    private static bool InvalidFilter(string? value) =>
        value is not null && (value.Length > 160 || value.Any(char.IsControl));

    private static DateOnly? Reminder(Document data) =>
        data.Due is null || data.NextService < data.Due ? data.NextService : data.Due;

    internal static async Task<IResult> ListAsync(AssetsDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants organizations,
        CancellationToken ct, Guid unitId = default, int page = 1, string? filter = null, string? search = null,
        string? location = null, string? category = null, Guid? historyId = null, Guid? round = null, Guid? reportId = null,
        string? stocktake = null)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        if (!Allowed(tenant, user.GetTenant(), user.GetUserId())) return Results.Forbid();
        if (!await organizations.HasScopeAsync(user.GetUserId(), unitId, AssetsPermissions.View, ct).ConfigureAwait(false) ||
            !await organizations.IsActiveUnitAsync(unitId, ct).ConfigureAwait(false)) return Results.Forbid();
        if (page is < 1 or > 100000 || search?.Length > 64 || filter is not (null or "due" or "missing"))
            return Results.BadRequest();
        if (stocktake is not null && (stocktake is not ("unscanned" or "mismatch" or "matched") ||
            !round.HasValue || round == Guid.Empty || reportId.HasValue || historyId.HasValue))
            return Results.BadRequest();
        if (reportId is Guid target)
        {
            if (historyId.HasValue) return Results.BadRequest();
            var showCosts = await organizations.HasScopeAsync(user.GetUserId(), unitId, AssetsPermissions.Manage, ct).ConfigureAwait(false);
            var version = await db.Entries.AsNoTracking()
                .Where(x => x.TenantId == tenant && x.UnitId == unitId && x.Id == target)
                .Select(x => (int?)x.Version).SingleOrDefaultAsync(ct).ConfigureAwait(false);
            if (version is not int last) return Results.NotFound();
            var snapshot = TimeProvider.System.GetUtcNow();
            var report = new ServiceReport();
            var stream = db.Set<Journal>().AsNoTracking().Where(x => x.TenantId == tenant &&
                x.UnitId == unitId && x.AssetId == target && x.Sequence <= last)
                .OrderBy(x => x.Sequence).Select(x => new { x.Sequence, x.Payload }).AsAsyncEnumerable();
            await foreach (var item in stream.WithCancellation(ct).ConfigureAwait(false))
            {
                try
                {
                    if (!report.TryAppend(item.Sequence, JsonSerializer.Deserialize<Movement>(item.Payload, JsonSerializerOptions.Web)))
                        return Results.Ok(new { complete = false });
                }
                catch (JsonException)
                {
                    return Results.Ok(new { complete = false });
                }
            }
            return Results.Ok(report.Snapshot(last, snapshot, showCosts));
        }
        if (historyId is Guid assetId)
        {
            var showCosts = await organizations.HasScopeAsync(user.GetUserId(), unitId, AssetsPermissions.Manage, ct).ConfigureAwait(false);
            var events = await db.Set<Journal>().AsNoTracking()
                .Where(x => x.TenantId == tenant && x.UnitId == unitId && x.AssetId == assetId)
                .OrderByDescending(x => x.Sequence).Skip((page - 1) * 20).Take(21).ToListAsync(ct).ConfigureAwait(false);
            return Results.Ok(new { more = events.Count > 20, items = events.Take(20).Select(x => new
            {
                x.Sequence, x.OperationId, movement = VisibleMovement(x.Payload, showCosts)
            }) });
        }
        if (InvalidFilter(location) || InvalidFilter(category)) return Results.BadRequest();
        var today = Rules.Today(TimeProvider.System.GetUtcNow());
        var query = db.Entries.AsNoTracking().Where(x => x.TenantId == tenant && x.UnitId == unitId);
        if (location is not null) query = query.Where(x => x.Location == location);
        if (category is not null) query = query.Where(x => x.Category == category);
        if (round.HasValue) query = query.Where(x => !x.Retired);
        if (filter == "due") query = query.Where(x => x.Reminder <= today);
        if (filter == "missing") query = query.Where(x => x.HasException);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var code = Rules.Normalize(search);
            var id = Guid.TryParse(search, out var label) ? label : Guid.Empty;
            query = query.Where(x => x.Id == id || x.Code == code);
        }
        // The unique round/asset index keeps this left join one-to-one. Select and
        // display the observation from the same statement, including during scans.
        var observations = db.Set<Observation>().AsNoTracking()
            .Where(x => x.TenantId == tenant && x.UnitId == unitId && x.RoundId == round);
        var register = from asset in query
                       join scan in observations on asset.Id equals scan.AssetId into scans
                       from scan in scans.DefaultIfEmpty()
                       select new { Asset = asset, Observed = (string?)scan.Location };
        register = stocktake switch
        {
            "unscanned" => register.Where(x => x.Observed == null),
            "mismatch" => register.Where(x => x.Observed != null && x.Observed != x.Asset.Location),
            "matched" => register.Where(x => x.Observed == x.Asset.Location),
            _ => register
        };
        var rows = await register.OrderBy(x => x.Asset.Code).Skip((page - 1) * 20).Take(21).ToListAsync(ct).ConfigureAwait(false);
        return Results.Ok(new
        {
            more = rows.Count > 20,
            today,
            items = rows.Take(20).Select(x => new { x.Asset.Id, x.Asset.Code, x.Asset.Version, x.Observed, data = Read(x.Asset) }).ToArray()
        });
    }

    private static Movement VisibleMovement(string payload, bool showCosts)
    {
        var movement = JsonSerializer.Deserialize<Movement>(payload, JsonSerializerOptions.Web) ?? throw new InvalidDataException();
        return showCosts ? movement : movement with { Charge = null };
    }

    internal static async Task<IResult> SaveAsync(Change request, AssetsDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, System.Security.Claims.ClaimsPrincipal principal,
        IOrganizationParticipants organizations, IUserProfileService users, CancellationToken ct, Guid unitId = default, Guid? round = null)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor) || principal.HasClaim(c => c.Type == ClaimConstants.ActorSubject))
            return Results.Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        // Share the organization lock with other writers, exclude grant and membership changes.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock_shared(hashtextextended({tenant}, 4104))", ct)
            .ConfigureAwait(false);
        if (!await organizations.HasScopeAsync(actor, unitId, AssetsPermissions.View, ct).ConfigureAwait(false) ||
            !await organizations.HasScopeAsync(actor, unitId, AssetsPermissions.Manage, ct).ConfigureAwait(false) ||
            !await organizations.IsActiveUnitAsync(unitId, ct).ConfigureAwait(false)) return Results.Forbid();
        var code = Rules.Normalize(request.Code);
        if (code is null || request.Version < 0) return Results.BadRequest();

        // The scan only inserts an observation, so the EF concurrency token alone cannot
        // protect it. Read the current version under the same row lock as every transition.
        var locked = db.Entries.FromSql($"""
            SELECT * FROM assets."Records"
            WHERE "TenantId" = {tenant} AND "UnitId" = {unitId} AND "Code" = {code}
            FOR UPDATE
            """);
        var row = await (request.Action == "scan" ? locked.AsNoTracking() : locked)
            .SingleOrDefaultAsync(ct).ConfigureAwait(false);
        if ((row?.Version ?? 0) != request.Version) return Results.Conflict();
        if (request.Charge is not null && request.Action != "charge") return Results.UnprocessableEntity();
        if (request.Action == "scan")
        {
            if (row is null || row.Retired) return Results.UnprocessableEntity();
            if (round is not Guid batch || batch == Guid.Empty) return Results.BadRequest();
            var result = await ScanAsync(db, row, request.Location, batch, actor, ct).ConfigureAwait(false);
            if (result is IStatusCodeHttpResult { StatusCode: StatusCodes.Status200OK }) await tx.CommitAsync(ct).ConfigureAwait(false);
            return result;
        }
        if (request.Action == "plan" && !await organizations.IsActiveMemberAsync(actor, unitId, ct).ConfigureAwait(false))
            return Results.UnprocessableEntity();
        if (request.Action is "issue" or "transfer")
        {
            if (!Guid.TryParse(request.Text, out var holder) ||
                !await organizations.IsActiveMemberAsync(holder, unitId, ct).ConfigureAwait(false) ||
                !(await users.GetAsync(holder.ToString(), ct).ConfigureAwait(false)).IsActive)
                return Results.UnprocessableEntity();
            request = request with { Text = holder.ToString() };
        }
        if (request.Action is "move" or "classify")
        {
            var value = (request.Action == "move" ? request.Location : request.Category)?.Trim();
            if (string.IsNullOrEmpty(value) || InvalidFilter(value)) return Results.UnprocessableEntity();
            var register = db.Entries.Where(x => x.TenantId == tenant && x.UnitId == unitId);
            if (!await register.AnyAsync(x => request.Action == "move" ? x.Location == value : x.Category == value, ct)
                .ConfigureAwait(false)) return Results.UnprocessableEntity();
        }
        var next = Rules.Apply(row is null ? null : Read(row), request, actor, TimeProvider.System.GetUtcNow());
        if (next is null) return Results.UnprocessableEntity();

        if (row is null)
        {
            row = new Entry { TenantId = tenant!, UnitId = unitId, Code = code, Version = 0, Payload = string.Empty };
            db.Entries.Add(row);
        }
        if (request.Action == "plan") row.Planner = actor;
        // The journal's tenant/unit operation index also deduplicates normalized source lines
        // across different assets and concurrent bookings, including retries at a fresh version.
        var operationId = next.History[^1].Charge is { } charge
            ? new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"asset-charge/{tenant}/{unitId:D}/{charge.SourceLine}")).AsSpan(0, 16))
            : request.OperationId ?? Guid.NewGuid();
        Append(db, row, next, operationId);

        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
            return Results.Ok(new { code, operationId, version = request.Version + 1 });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict();
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Conflict();
        }
    }

    internal static void Append(AssetsDbContext db, Entry row, Document next, Guid operationId)
    {
        var movement = next.History[^1];
        row.Version++;
        row.Payload = JsonSerializer.Serialize(next with { History = [movement with { Charge = null }] }, JsonSerializerOptions.Web);
        row.Reminder = Reminder(next);
        row.HasException = next.Exception is not null;
        row.Location = next.Location;
        row.Category = next.Category;
        row.Retired = next.Status == "retired";
        row.PlanDue = next.Status == "ready" ? next.NextService : null;
        db.Set<Journal>().Add(new Journal
        {
            TenantId = row.TenantId, UnitId = row.UnitId, AssetId = row.Id, Sequence = row.Version,
            OperationId = operationId, Payload = JsonSerializer.Serialize(movement, JsonSerializerOptions.Web)
        });
    }

    private static async Task<IResult> ScanAsync(AssetsDbContext db, Entry row, string? location, Guid round,
        Guid actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(location) || location.Length > 160 || location.Any(char.IsControl))
            return Results.BadRequest();
        db.Set<Observation>().Add(new Observation
        {
            TenantId = row.TenantId, UnitId = row.UnitId, AssetId = row.Id, Actor = actor,
            At = TimeProvider.System.GetUtcNow(), Location = location.Trim(), RoundId = round
        });
        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return Results.Ok(new { row.Code, row.Version });
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Conflict();
        }
    }
}
