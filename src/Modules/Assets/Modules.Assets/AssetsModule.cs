using Hangfire;
using Asp.Versioning;
using GhaylAssets.Modules.Organizations.Contracts;
using GhaylAssets.Framework.Persistence;
using GhaylAssets.Framework.Shared.Constants;
using GhaylAssets.Framework.Shared.Identity.Authorization;
using GhaylAssets.Framework.Web.Modules;
using GhaylAssets.Modules.Assets.Contracts.Authorization;
using GhaylAssets.Modules.Assets.Data;
using GhaylAssets.Modules.Assets.Features.v1;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Assets.Tests")]
[assembly: GhaylModule(typeof(GhaylAssets.Modules.Assets.AssetsModule), 1800)]

namespace GhaylAssets.Modules.Assets;

public sealed class AssetsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(AssetsPermissions.All);
        builder.Services.AddSingleton<IOrganizationScopePermissions, AssetScope>();
        builder.Services.AddScoped<ServicePlanJob>();
        builder.Services.AddScoped<ServicePlanScanner>();
        builder.Services.AddHeroDbContext<AssetsDbContext>();
        builder.Services.AddScoped<IDbInitializer, AssetsDbInitializer>();
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // No module-specific middleware.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.ServiceProvider.GetService<IRecurringJobManager>()?.AddOrUpdate<ServicePlanJob>(
            "assets-service-plans", job => job.RunAsync(CancellationToken.None), "*/15 * * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/assets")
            .WithTags("Assets")
            .WithApiVersionSet(versions)
            .RequireAuthorization();

        group.MapGet("/units", Records.UnitsAsync).WithName("ListAssetsUnits")
            .RequirePermission(AssetsPermissions.View);
        group.MapGet("/records", Records.ListAsync).WithName("ListAssetsRecords")
            .RequirePermission(AssetsPermissions.View);
        group.MapPost("/records", Records.SaveAsync).WithName("SaveAssetsRecord")
            .RequirePermission(AssetsPermissions.Manage);
    }
}

internal sealed class AssetScope : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } = [AssetsPermissions.View, AssetsPermissions.Manage];
}
