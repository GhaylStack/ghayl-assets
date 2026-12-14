using FluentValidation;
using GhaylAssets.Modules.Chat.Contracts.v1.Commands;

namespace GhaylAssets.Modules.Chat.Features.v1.Messages.PinMessage;

public sealed class PinMessageCommandValidator : AbstractValidator<PinMessageCommand>
{
    public PinMessageCommandValidator()
    {
        RuleFor(x => x.MessageId).NotEmpty();
    }
}
