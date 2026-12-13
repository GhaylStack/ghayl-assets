using GhaylAssets.Api;
using GhaylAssets.Framework.Eventing;
using GhaylAssets.Framework.Web;
using GhaylAssets.Framework.Web.Modules;
using GhaylAssets.Modules.Auditing;
using GhaylAssets.Modules.Identity;
using GhaylAssets.Modules.Identity.Contracts.v1.Tokens.TokenGeneration;
using GhaylAssets.Modules.Identity.Features.v1.Tokens.TokenGeneration;
using GhaylAssets.Modules.Multitenancy;
using GhaylAssets.Modules.Multitenancy.Contracts.v1.GetTenantStatus;
using GhaylAssets.Modules.Webhooks;
using GhaylAssets.Modules.Billing;
using GhaylAssets.Modules.Catalog;
using GhaylAssets.Modules.Organizations;
using GhaylAssets.Modules.Workflows;
using GhaylAssets.Modules.Reporting;
using GhaylAssets.Modules.Tickets;
using GhaylAssets.Modules.Multitenancy.Features.v1.GetTenantStatus;
using System.Reflection;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
DevelopmentSettings.AddLocalOverride(builder);

// Serialize enums as string names (reads still accept names or integers). [Flags] enums (AuditTag, BodyCapture)
// opt back to numeric via their own NumericEnumConverter since comma-joined flag strings break bitwise consumers. Frontends mirror this as string unions.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

if (builder.Environment.IsProduction())
{
    static void Require(IConfiguration config, string key)
    {
        if (string.IsNullOrWhiteSpace(config[key]))
        {
            throw new InvalidOperationException($"Missing required configuration '{key}' in Production.");
        }
    }

    var config = builder.Configuration;
    Require(config, "DatabaseOptions:ConnectionString");
    Require(config, "CachingOptions:Redis");
    Require(config, "JwtOptions:SigningKey");

    // Password-reset / confirmation links are built from this; without it those flows can only 500.
    // Absolute http(s) only: on Unix, Uri.TryCreate also accepts "/path" as a file:// URI.
    if (!Uri.TryCreate(config["FrontendOptions:DefaultOrigin"], UriKind.Absolute, out Uri? defaultOrigin)
        || (defaultOrigin.Scheme != Uri.UriSchemeHttp && defaultOrigin.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            "Missing required configuration 'FrontendOptions:DefaultOrigin' in Production: set it to your dashboard URL, e.g. \"https://app.example.com\".");
    }
}

builder.Services.AddMediator(o =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.Assemblies = [
        typeof(GenerateTokenCommand),
        typeof(GenerateTokenCommandHandler),
        typeof(GetTenantStatusQuery),
        typeof(GetTenantStatusQueryHandler),
        typeof(GhaylAssets.Modules.Auditing.Contracts.AuditEnvelope),
        typeof(GhaylAssets.Modules.Auditing.Persistence.AuditDbContext),
        typeof(GhaylAssets.Modules.Webhooks.Contracts.v1.CreateWebhookSubscription.CreateWebhookSubscriptionCommand),
        typeof(GhaylAssets.Modules.Webhooks.WebhooksModule),
        typeof(GhaylAssets.Modules.Billing.Contracts.BillingContractsMarker),
        typeof(GhaylAssets.Modules.Billing.BillingModule),
        typeof(GhaylAssets.Modules.Assets.Contracts.AssetsContractsMarker),
        typeof(GhaylAssets.Modules.Catalog.Contracts.CatalogContractsMarker),
        typeof(GhaylAssets.Modules.Organizations.Contracts.OrganizationsContractsMarker),
        typeof(GhaylAssets.Modules.Workflows.Contracts.WorkflowsContractsMarker),
        typeof(GhaylAssets.Modules.Reporting.Contracts.ReportingContractsMarker),
        typeof(GhaylAssets.Modules.Assets.AssetsModule),
        typeof(GhaylAssets.Modules.Catalog.CatalogModule),
        typeof(GhaylAssets.Modules.Organizations.OrganizationsModule),
        typeof(GhaylAssets.Modules.Workflows.WorkflowsModule),
        typeof(GhaylAssets.Modules.Reporting.ReportingModule),
        typeof(GhaylAssets.Modules.Tickets.Contracts.TicketsContractsMarker),
        typeof(GhaylAssets.Modules.Tickets.TicketsModule),
        typeof(GhaylAssets.Modules.Files.Contracts.v1.Commands.RequestUploadUrlCommand),
        typeof(GhaylAssets.Modules.Files.FilesModule),
        typeof(GhaylAssets.Modules.Chat.Contracts.v1.Commands.CreateChannelCommand),
        typeof(GhaylAssets.Modules.Chat.ChatModule),
        typeof(GhaylAssets.Modules.Notifications.Contracts.v1.Commands.MarkNotificationReadCommand),
        typeof(GhaylAssets.Modules.Notifications.NotificationsModule)];
});

var moduleAssemblies = new Assembly[]
{
    typeof(IdentityModule).Assembly,
    typeof(MultitenancyModule).Assembly,
    typeof(AuditingModule).Assembly,
    typeof(GhaylAssets.Modules.Files.FilesModule).Assembly,
    typeof(WebhooksModule).Assembly,
    typeof(BillingModule).Assembly,
    typeof(GhaylAssets.Modules.Assets.AssetsModule).Assembly,
    typeof(CatalogModule).Assembly,
    typeof(OrganizationsModule).Assembly,
    typeof(WorkflowsModule).Assembly,
    typeof(ReportingModule).Assembly,
    typeof(TicketsModule).Assembly,
    typeof(GhaylAssets.Modules.Chat.ChatModule).Assembly,
    typeof(GhaylAssets.Modules.Notifications.NotificationsModule).Assembly,
};

builder.AddHeroPlatform(o =>
{
    o.EnableCaching = true;
    o.EnableMailing = true;
    o.EnableJobs = true;
    o.EnableQuotas = true;
    o.EnableSse = true;
    o.EnableRealtime = true;
});

// The transactional outbox is framework infrastructure with exactly one owner
// (EventingDbContext), so the host registers it once for every module (issue #1349).
builder.Services.AddEventingCore(builder.Configuration);

builder.AddModules(moduleAssemblies);

// Self-heal deployments carrying retired per-module `{module}-outbox-dispatcher` Hangfire recurring jobs
// (the outbox is now dispatched by OutboxDispatcherHostedService). No-op once the storage is clean.
builder.Services.AddHostedService<GhaylAssets.Api.OrphanedOutboxRecurringJobCleanupService>();

// Demo data is provisioned by the DbMigrator's `seed-demo` verb, not the API — the API never mutates data on startup.
// See src/Host/GhaylAssets.DbMigrator/README.md.

var app = builder.Build();

app.UseHeroMultiTenantDatabases();
app.UseHeroPlatform(p =>
{
    p.MapModules = true;
    p.ServeStaticFiles = true;
    p.UseQuotas = true;
    p.MapSseEndpoints = true;
    p.MapRealtime = true;
});

app.MapGet("/", () => Results.Ok(new { message = "hello world!" }))
   .WithTags("GhaylAssets")
   .AllowAnonymous();
await app.RunAsync();
