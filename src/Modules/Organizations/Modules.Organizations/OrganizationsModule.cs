using GhaylAssets.Modules.Reporting.Contracts;
using GhaylAssets.Modules.Organizations.Reporting;
using GhaylAssets.Modules.Organizations.Features.v1.RevokeScopeGrant;
using GhaylAssets.Modules.Organizations.Features.v1.AddScopeGrant;
using GhaylAssets.Modules.Organizations.Features.v1.EndMembership;
using GhaylAssets.Modules.Organizations.Features.v1.AddMembership;
using GhaylAssets.Modules.Organizations.Features.v1.SetUnitActivity;
using GhaylAssets.Modules.Organizations.Features.v1.MoveUnit;
using GhaylAssets.Modules.Organizations.Features.v1.UpdateUnit;
using GhaylAssets.Modules.Organizations.Features.v1.CreateUnit;
using GhaylAssets.Modules.Organizations.Features.v1.SaveUnitType;
using GhaylAssets.Modules.Organizations.Features.v1.GetUnitHistory;
using GhaylAssets.Modules.Organizations.Features.v1.GetScopeGrants;
using GhaylAssets.Modules.Organizations.Features.v1.GetMemberships;
using GhaylAssets.Modules.Organizations.Features.v1.GetUnit;
using GhaylAssets.Modules.Organizations.Features.v1.GetUnitTree;
using GhaylAssets.Modules.Organizations.Features.v1.SearchUnits;
using GhaylAssets.Modules.Organizations.Features.v1.ListUnitTypes;
using GhaylAssets.Modules.Organizations.Features.v1.GetOrganizationCapabilities;
using Asp.Versioning;
using GhaylAssets.Framework.Persistence;
using GhaylAssets.Framework.Shared.Constants;
using GhaylAssets.Framework.Web.Modules;
using GhaylAssets.Modules.Organizations.Authorization;
using GhaylAssets.Modules.Organizations.Contracts;
using GhaylAssets.Modules.Organizations.Contracts.Authorization;
using GhaylAssets.Modules.Organizations.Data;
using GhaylAssets.Modules.Organizations.Features;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylAssets.Modules.Organizations.OrganizationsModule), 900)]

namespace GhaylAssets.Modules.Organizations;

public sealed class OrganizationsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDirectoryScope, DirectoryScope>();
        PermissionConstants.Register(OrganizationsPermissions.All);
        builder.Services.AddHeroDbContext<OrganizationsDbContext>();
        builder.Services.AddScoped<IDbInitializer, OrganizationsDbInitializer>();
        builder.Services.AddScoped<OrganizationAccess>();
        builder.Services.AddScoped<IOrganizationAccess>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationDuty>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationParticipants>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<OrganizationWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<OrganizationsDbContext>("db:organizations");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versionSet = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/organizations")
            .WithTags("Organizations").WithApiVersionSet(versionSet).RequireAuthorization();

        group.MapGetOrganizationCapabilitiesEndpoint();
        group.MapListUnitTypesEndpoint();
        group.MapSearchUnitsEndpoint();
        group.MapGetUnitTreeEndpoint();
        group.MapGetUnitEndpoint();
        group.MapGetMembershipsEndpoint();
        group.MapGetScopeGrantsEndpoint();
        group.MapGetUnitHistoryEndpoint();
        group.MapSetUnitTypeEndpoint();
        group.MapCreateUnitEndpoint();
        group.MapUpdateUnitEndpoint();
        group.MapSetUnitParentEndpoint();
        group.MapSetUnitActivityEndpoint();
        group.MapAddMembershipEndpoint();
        group.MapEndMembershipEndpoint();
        group.MapAddScopeGrantEndpoint();
        group.MapRevokeScopeGrantEndpoint();
    }
}
