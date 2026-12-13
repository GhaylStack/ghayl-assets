using FluentValidation;
using GhaylAssets.Framework.Core.Localization;
using GhaylAssets.Modules.Identity.Contracts.v1.Groups.DeleteGroup;
using Microsoft.Extensions.Localization;

namespace GhaylAssets.Modules.Identity.Features.v1.Groups.DeleteGroup;

public sealed class DeleteGroupCommandValidator : AbstractValidator<DeleteGroupCommand>
{
    public DeleteGroupCommandValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(_ => localizer["Validation.GroupIdRequired"]);
    }
}