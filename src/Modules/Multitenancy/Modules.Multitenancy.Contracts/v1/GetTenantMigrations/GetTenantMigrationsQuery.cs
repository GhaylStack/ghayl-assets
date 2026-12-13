using GhaylAssets.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Multitenancy.Contracts.v1.GetTenantMigrations;

public sealed record GetTenantMigrationsQuery : IQuery<IReadOnlyCollection<TenantMigrationStatusDto>>;