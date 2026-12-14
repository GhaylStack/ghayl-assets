using GhaylAssets.Framework.Core.Domain;
using GhaylAssets.Modules.Tickets.Contracts.Dtos;

namespace GhaylAssets.Modules.Tickets.Domain.Events;

public sealed record TicketStatusChangedDomainEvent(
    Guid TicketId,
    TicketStatus PreviousStatus,
    TicketStatus NewStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
