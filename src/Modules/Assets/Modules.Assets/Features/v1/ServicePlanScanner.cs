using GhaylAssets.Framework.Eventing.Abstractions;
using GhaylAssets.Modules.Assets.Contracts.Authorization;
using GhaylAssets.Modules.Assets.Contracts.v1;
using GhaylAssets.Modules.Assets.Data;
using GhaylAssets.Modules.Organizations.Contracts;
using Microsoft.EntityFrameworkCore;

namespace GhaylAssets.Modules.Assets.Features.v1;

public sealed class ServicePlanScanner(AssetsDbContext db, TimeProvider clock, IOrganizationDuty duty, IOutboxWriter outbox)
{
    public async Task<int> ScanAsync(CancellationToken ct = default)
    {
        var tenant = db.TenantInfo?.Id ?? throw new InvalidOperationException("Missing tenant.");
        await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({tenant}, 4104))", ct).ConfigureAwait(false);
        var now = clock.GetUtcNow();
        var today = Rules.Today(now);
        var rows = await db.Entries.Where(x => x.TenantId == tenant && x.PlanDue <= today && x.Planner != null)
            .OrderBy(x => x.PlanDue).ThenBy(x => x.Id).Take(50).ToListAsync(ct).ConfigureAwait(false);
        int scheduled = 0;
        foreach (var row in rows)
        {
            if (row.Planner is not Guid planner || row.PlanDue is null) continue;
            if (!await duty.IsEligibleAsync(tenant, planner, row.UnitId, AssetsPermissions.View, ct).ConfigureAwait(false) ||
                !await duty.IsEligibleAsync(tenant, planner, row.UnitId, AssetsPermissions.Manage, ct).ConfigureAwait(false))
            {
                // Keep the reminder visible and give other plans a turn.
                row.PlanDue = today.AddDays(1);
                continue;
            }
            var current = Records.Read(row);
            if (current.NextService is not DateOnly due) continue;
            var next = Rules.Apply(current, new Change(row.Code, row.Version, "preventive",
                "صيانة دورية · Scheduled service", Due: due), planner, now);
            if (next is null) continue;
            var id = Guid.NewGuid();
            Records.Append(db, row, next, id);
            await outbox.AddAsync(new ServiceDue(id, now.UtcDateTime, tenant, row.Id.ToString(),
                "Assets", row.UnitId, planner, due), ct).ConfigureAwait(false);
            scheduled++;
        }
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        return scheduled;
    }
}
