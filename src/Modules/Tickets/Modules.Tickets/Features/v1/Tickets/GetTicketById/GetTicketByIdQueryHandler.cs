using GhaylAssets.Modules.Tickets.Sla;
using GhaylAssets.Framework.Core.Exceptions;
using GhaylAssets.Modules.Tickets.Contracts.Dtos;
using GhaylAssets.Modules.Tickets.Localization;
using GhaylAssets.Modules.Tickets.Contracts.v1.Tickets;
using GhaylAssets.Modules.Tickets.Data;
using GhaylAssets.Modules.Tickets.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylAssets.Modules.Tickets.Features.v1.Tickets.GetTicketById;

public sealed class GetTicketByIdQueryHandler(TicketsDbContext dbContext, TicketServiceLevels sla)
    : IQueryHandler<GetTicketByIdQuery, TicketDto>
{
    public async ValueTask<TicketDto> Handle(GetTicketByIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var visible = await sla.VisibleAsync(cancellationToken).ConfigureAwait(false);
        var ticket = await visible
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == query.TicketId, cancellationToken)
            .ConfigureAwait(false);

        if (ticket is null)
        {
            throw new NotFoundException($"Ticket {query.TicketId} not found.")
                .Localized<TicketsResources>("Tickets.TicketNotFound", query.TicketId);
        }

        int commentCount = await dbContext.TicketComments
            .CountAsync(c => c.TicketId == ticket.Id, cancellationToken)
            .ConfigureAwait(false);

        return ticket.ToDto(commentCount, sla.Now);
    }
}
