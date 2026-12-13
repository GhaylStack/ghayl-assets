using GhaylAssets.Framework.Core.Exceptions;
using GhaylAssets.Modules.Identity.Contracts.Services;
using GhaylAssets.Framework.Eventing.Abstractions;
using GhaylAssets.Framework.Web.Realtime;
using GhaylAssets.Modules.Assets.Contracts.Authorization;
using GhaylAssets.Modules.Assets.Contracts.v1;
using GhaylAssets.Modules.Notifications.Data;
using GhaylAssets.Modules.Notifications.Domain;
using GhaylAssets.Modules.Organizations.Contracts;
using Microsoft.AspNetCore.SignalR;

namespace GhaylAssets.Modules.Notifications.IntegrationEventHandlers;

public sealed class ServiceDueHandler(NotificationsDbContext db, IHubContext<AppHub> hub, IOrganizationDuty duty,
    IUserProfileService profiles)
    : IIntegrationEventHandler<ServiceDue>
{
    public async Task HandleAsync(ServiceDue @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (@event.TenantId is not string tenant || db.TenantInfo?.Id != tenant ||
            !await duty.IsEligibleAsync(tenant, @event.RecipientId, @event.UnitId, AssetsPermissions.View, ct).ConfigureAwait(false))
            return;

        // Delivery can run long after scheduling, when an account still has grants but is disabled.
        try
        {
            if (!(await profiles.GetAsync(@event.RecipientId.ToString(), ct).ConfigureAwait(false)).IsActive) return;
        }
        catch (NotFoundException)
        {
            return;
        }

        // Leave all equipment and custody details behind the live unit permission check.
        var item = Notification.Create(@event.RecipientId.ToString(), "assets.due", "صيانة مستحقة · Service due",
            @event.Due.ToString("O", System.Globalization.CultureInfo.InvariantCulture), "/assets", @event.Source,
            new { @event.Due }, @event.Id);
        await NotificationDelivery.DeliverAsync(db, hub, tenant, item, ct).ConfigureAwait(false);
    }
}
