using GhaylAssets.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Multitenancy.Contracts.v1.GetTenantTheme;

public sealed record GetTenantThemeQuery : IQuery<TenantThemeDto>;