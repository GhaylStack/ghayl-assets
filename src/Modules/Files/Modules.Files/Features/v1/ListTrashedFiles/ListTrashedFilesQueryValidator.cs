using FluentValidation;
using GhaylAssets.Modules.Files.Contracts.v1.Queries;

namespace GhaylAssets.Modules.Files.Features.v1.ListTrashedFiles;

public sealed class ListTrashedFilesQueryValidator : AbstractValidator<ListTrashedFilesQuery>
{
    public ListTrashedFilesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}
