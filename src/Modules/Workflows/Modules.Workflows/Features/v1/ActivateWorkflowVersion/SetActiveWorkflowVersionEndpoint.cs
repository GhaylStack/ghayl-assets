using GhaylAssets.Framework.Web.Idempotency;
using GhaylAssets.Framework.Shared.Identity.Authorization;
using GhaylAssets.Modules.Workflows.Contracts;
using GhaylAssets.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylAssets.Modules.Workflows.Features.v1.ActivateWorkflowVersion;

public static class SetActiveWorkflowVersionEndpoint
{
    internal static RouteHandlerBuilder MapSetActiveWorkflowVersionEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/definitions/activate", async (ActivateWorkflowVersionCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("SetActiveWorkflowVersion").RequirePermission(WorkflowPermissions.ManageDefinitions)
            .WithIdempotency();
}
