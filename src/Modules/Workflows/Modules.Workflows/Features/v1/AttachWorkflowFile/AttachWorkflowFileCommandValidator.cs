using FluentValidation;
using GhaylAssets.Modules.Workflows.Contracts.v1;

namespace GhaylAssets.Modules.Workflows.Features.v1.AttachWorkflowFile;

public sealed class AttachWorkflowFileCommandValidator : AbstractValidator<AttachWorkflowFileCommand>
{
    public AttachWorkflowFileCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FileId).NotEmpty();
    }
}
