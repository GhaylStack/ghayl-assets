using GhaylAssets.Framework.Eventing.Abstractions;

namespace GhaylAssets.Modules.Assets.Contracts.v1;

public sealed record ServiceDue(Guid Id, DateTime OccurredOnUtc, string? TenantId, string CorrelationId,
    string Source, Guid UnitId, Guid RecipientId, DateOnly Due) : IIntegrationEvent;
