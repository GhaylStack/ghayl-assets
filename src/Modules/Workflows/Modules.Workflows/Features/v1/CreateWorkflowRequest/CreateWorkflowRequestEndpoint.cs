using GhaylAssets.Framework.Web.Idempotency;
using GhaylAssets.Framework.Shared.Identity.Authorization;
using GhaylAssets.Modules.Workflows.Contracts;
using GhaylAssets.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylAssets.Modules.Workflows.Features.v1.CreateWorkflowRequest;

public static class CreateWorkflowRequestEndpoint
{
    internal static RouteHandlerBuilder MapCreateWorkflowRequestEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/requests", async (CreateWorkflowRequestCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("CreateWorkflowRequest").RequirePermission(WorkflowPermissions.Request)
            .WithIdempotency();
}
