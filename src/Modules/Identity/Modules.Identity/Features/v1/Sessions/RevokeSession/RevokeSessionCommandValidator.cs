using FluentValidation;
using GhaylAssets.Framework.Core.Localization;
using GhaylAssets.Modules.Identity.Contracts.v1.Sessions.RevokeSession;
using Microsoft.Extensions.Localization;

namespace GhaylAssets.Modules.Identity.Features.v1.Sessions.RevokeSession;

public sealed class RevokeSessionCommandValidator : AbstractValidator<RevokeSessionCommand>
{
    public RevokeSessionCommandValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.SessionId)
            .NotEmpty().WithMessage(_ => localizer["Validation.SessionIdRequired"]);
    }
}