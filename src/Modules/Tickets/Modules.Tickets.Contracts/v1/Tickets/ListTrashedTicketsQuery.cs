using GhaylAssets.Framework.Shared.Persistence;
using GhaylAssets.Modules.Tickets.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Tickets.Contracts.v1.Tickets;

public sealed record ListTrashedTicketsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<TicketDto>>;
