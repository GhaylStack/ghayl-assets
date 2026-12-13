using GhaylAssets.Framework.Core.Domain;
using GhaylAssets.Modules.Chat.Contracts.v1.DTOs;

namespace GhaylAssets.Modules.Chat.Domain.Events;

public sealed record ChannelCreatedDomainEvent(
    Guid ChannelId,
    ChannelType Type,
    string? Name,
    string CreatedByUserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
