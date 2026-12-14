using GhaylAssets.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylAssets.Modules.Identity.Contracts.v1.Impersonation.EndImpersonation;

public sealed record EndImpersonationCommand() : ICommand<TokenResponse>;
