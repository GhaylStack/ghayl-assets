using GhaylAssets.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Multitenancy.Contracts.v1.TenantProvisioning;

public sealed record RetryTenantProvisioningCommand(string TenantId) : ICommand<TenantProvisioningStatusDto>;