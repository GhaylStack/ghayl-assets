using GhaylAssets.Framework.Shared.Persistence;
using GhaylAssets.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Catalog.Contracts.v1.Categories;

public sealed record ListTrashedCategoriesQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<CategoryDto>>;
