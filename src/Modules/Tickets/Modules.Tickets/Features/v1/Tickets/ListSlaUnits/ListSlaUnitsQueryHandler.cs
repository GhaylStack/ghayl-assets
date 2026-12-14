using GhaylAssets.Modules.Organizations.Contracts;
using GhaylAssets.Modules.Tickets.Contracts.Authorization;
using GhaylAssets.Modules.Tickets.Contracts.v1.Tickets;
using Mediator;

namespace GhaylAssets.Modules.Tickets.Features.v1.Tickets.ListSlaUnits;

public sealed class ListSlaUnitsQueryHandler(IOrganizationParticipants organizations) : IQueryHandler<ListSlaUnitsQuery, IReadOnlyList<SlaUnitDto>>
{
    public async ValueTask<IReadOnlyList<SlaUnitDto>> Handle(ListSlaUnitsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var units = await organizations.ListActiveUnitsAsync(TicketsPermissions.Tickets.View, cancellationToken).ConfigureAwait(false);
        return units.Select(unit => new SlaUnitDto(unit.Id, unit.Name, unit.ArabicName)).ToList();
    }
}
