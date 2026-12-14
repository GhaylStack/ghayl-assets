using GhaylAssets.Framework.Core.Exceptions;
using GhaylAssets.Modules.Billing.Contracts.v1.Plans;
using GhaylAssets.Modules.Billing.Data;
using GhaylAssets.Modules.Billing.Localization;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylAssets.Modules.Billing.Features.v1.Plans.UpdatePlan;

public sealed class UpdatePlanCommandHandler(BillingDbContext dbContext)
    : ICommandHandler<UpdatePlanCommand, Guid>
{
    public async ValueTask<Guid> Handle(UpdatePlanCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var plan = await dbContext.Plans.FirstOrDefaultAsync(p => p.Id == command.PlanId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Plan {command.PlanId} not found.")
                .Localized<BillingResources>("Billing.PlanNotFound", command.PlanId);

        plan.Update(command.Name, command.MonthlyBasePrice, command.OverageRates, command.Interval, command.AnnualPrice);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return plan.Id;
    }
}
