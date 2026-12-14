using GhaylAssets.Modules.Auditing.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Auditing.Contracts.v1.GetAuditById;

public sealed record GetAuditByIdQuery(Guid Id) : IQuery<AuditDetailDto>;