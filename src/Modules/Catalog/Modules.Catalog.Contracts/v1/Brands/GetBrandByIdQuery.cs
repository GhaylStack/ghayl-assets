using GhaylAssets.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Catalog.Contracts.v1.Brands;

public sealed record GetBrandByIdQuery(Guid BrandId) : IQuery<BrandDto>;
