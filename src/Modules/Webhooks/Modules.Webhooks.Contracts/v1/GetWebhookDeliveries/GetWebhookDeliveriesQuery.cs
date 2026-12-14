using GhaylAssets.Framework.Shared.Persistence;
using GhaylAssets.Modules.Webhooks.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Webhooks.Contracts.v1.GetWebhookDeliveries;

public sealed record GetWebhookDeliveriesQuery(Guid SubscriptionId, int PageNumber = 1, int PageSize = 10)
    : IQuery<PagedResponse<WebhookDeliveryDto>>;
