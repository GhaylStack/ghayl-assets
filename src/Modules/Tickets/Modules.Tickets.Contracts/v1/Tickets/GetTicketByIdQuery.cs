using GhaylAssets.Modules.Tickets.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Tickets.Contracts.v1.Tickets;

public sealed record GetTicketByIdQuery(Guid TicketId) : IQuery<TicketDto>;
