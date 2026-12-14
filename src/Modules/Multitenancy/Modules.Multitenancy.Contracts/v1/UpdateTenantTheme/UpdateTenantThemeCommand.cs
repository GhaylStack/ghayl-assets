using GhaylAssets.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Multitenancy.Contracts.v1.UpdateTenantTheme;

public sealed record UpdateTenantThemeCommand(TenantThemeDto Theme) : ICommand;