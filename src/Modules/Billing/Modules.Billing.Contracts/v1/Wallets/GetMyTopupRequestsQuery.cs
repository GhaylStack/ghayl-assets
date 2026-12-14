using GhaylAssets.Framework.Shared.Persistence;
using GhaylAssets.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyTopupRequestsQuery(
    TopupRequestStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<TopupRequestDto>>;
