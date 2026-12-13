using FluentValidation;
using GhaylAssets.Modules.Webhooks.Contracts.v1.TestWebhookSubscription;

namespace GhaylAssets.Modules.Webhooks.Features.v1.TestWebhookSubscription;

public sealed class TestWebhookSubscriptionCommandValidator : AbstractValidator<TestWebhookSubscriptionCommand>
{
    public TestWebhookSubscriptionCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
