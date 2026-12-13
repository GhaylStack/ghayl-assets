using GhaylAssets.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Catalog.Contracts.v1.Categories;

public sealed record GetCategoryTreeQuery : IQuery<IReadOnlyList<CategoryTreeNodeDto>>;
