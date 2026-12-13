using GhaylAssets.Modules.Organizations.Contracts;
using GhaylAssets.Modules.Assets.Contracts.Authorization;
using System.Text.Json;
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

    private static Document Read(Entry entry) =>
        JsonSerializer.Deserialize<Document>(entry.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidDataException();

    internal static async Task<IResult> UnitsAsync(IOrganizationParticipants organizations, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, CancellationToken ct)
    {
        if (!Allowed(accessor.MultiTenantContext.TenantInfo?.Id, user.GetTenant(), user.GetUserId()))
            return Results.Forbid();
        return Results.Ok(await organizations.ListActiveUnitsAsync(AssetsPermissions.View, ct).ConfigureAwait(false));
    }

    private static DateOnly? Reminder(Document data) =>
        data.Due is null || data.NextService < data.Due ? data.NextService : data.Due;

    internal static async Task<IResult> ListAsync(AssetsDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants organizations,
        CancellationToken ct, Guid unitId = default, int page = 1, string? filter = null, string? search = null)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        if (!Allowed(tenant, user.GetTenant(), user.GetUserId())) return Results.Forbid();
        if (!await organizations.HasScopeAsync(user.GetUserId(), unitId, AssetsPermissions.View, ct).ConfigureAwait(false) ||
            !await organizations.IsActiveUnitAsync(unitId, ct).ConfigureAwait(false)) return Results.Forbid();
        if (page is < 1 or > 100000 || search?.Length > 64 || filter is not (null or "due" or "missing"))
            return Results.BadRequest();
        var today = Rules.Today(TimeProvider.System.GetUtcNow());
        var query = db.Entries.AsNoTracking().Where(x => x.TenantId == tenant && x.UnitId == unitId);
        if (filter == "due") query = query.Where(x => x.Reminder <= today);
        if (filter == "missing") query = query.Where(x => x.HasException);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var code = Rules.Normalize(search);
            var id = Guid.TryParse(search, out var label) ? label : Guid.Empty;
            query = query.Where(x => x.Id == id || x.Code == code);
        }
        var rows = await query.OrderBy(x => x.Code).Skip((page - 1) * 20).Take(21).ToListAsync(ct).ConfigureAwait(false);
        return Results.Ok(new
        {
            more = rows.Count > 20,
            today,
            items = rows.Take(20).Select(x => new { x.Id, x.Code, x.Version, data = Read(x) }).ToArray()
        });
    }

    internal static async Task<IResult> SaveAsync(Change request, AssetsDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, HttpContext http,
        IOrganizationParticipants organizations, CancellationToken ct, Guid unitId = default)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor) || http.User.HasClaim(c => c.Type == ClaimConstants.ActorSubject))
            return Results.Forbid();
        if (!await organizations.HasScopeAsync(actor, unitId, AssetsPermissions.View, ct).ConfigureAwait(false) ||
            !await organizations.HasScopeAsync(actor, unitId, AssetsPermissions.Manage, ct).ConfigureAwait(false) ||
            !await organizations.IsActiveUnitAsync(unitId, ct).ConfigureAwait(false)) return Results.Forbid();
        var code = Rules.Normalize(request.Code);
        if (code is null || request.Version < 0) return Results.BadRequest();

        var row = await db.Entries.SingleOrDefaultAsync(x => x.TenantId == tenant && x.UnitId == unitId && x.Code == code, ct)
            .ConfigureAwait(false);
        if ((row?.Version ?? 0) != request.Version) return Results.Conflict();
        var next = Rules.Apply(row is null ? null : Read(row), request, actor, TimeProvider.System.GetUtcNow());
        if (next is null) return Results.UnprocessableEntity();
        var payload = JsonSerializer.Serialize(next, JsonSerializerOptions.Web);
        if (row is null)
        {
            row = new Entry { TenantId = tenant!, UnitId = unitId, Code = code, Version = 1, Payload = payload };
            db.Entries.Add(row);
        }
        else
        {
            row.Payload = payload;
            row.Version++;
        }

        row.Reminder = Reminder(next);
        row.HasException = next.Exception is not null;

        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return Results.Ok(new { code, version = request.Version + 1 });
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
}
