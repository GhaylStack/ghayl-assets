using GhaylAssets.Framework.Core.Domain;
using GhaylAssets.Modules.Files.Contracts.v1.DTOs;

namespace GhaylAssets.Modules.Files.Domain.Events;

public sealed record FileFinalizedDomainEvent(
    Guid FileAssetId,
    string OwnerType,
    Guid? OwnerId,
    FileAssetStatus FinalStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
