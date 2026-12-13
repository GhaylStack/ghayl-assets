using GhaylAssets.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylAssets.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyWalletQuery : IQuery<WalletDto>;
