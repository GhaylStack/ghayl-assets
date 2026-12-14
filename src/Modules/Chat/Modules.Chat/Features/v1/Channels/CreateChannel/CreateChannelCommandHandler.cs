using GhaylAssets.Framework.Core.Context;
using GhaylAssets.Framework.Core.Exceptions;
using GhaylAssets.Modules.Chat.Contracts.v1.Commands;
using GhaylAssets.Modules.Chat.Data;
using GhaylAssets.Modules.Chat.Domain;
using Mediator;

namespace GhaylAssets.Modules.Chat.Features.v1.Channels.CreateChannel;

public sealed class CreateChannelCommandHandler(
    ChatDbContext db,
    ICurrentUser currentUser)
    : ICommandHandler<CreateChannelCommand, Guid>
{
    public async ValueTask<Guid> Handle(CreateChannelCommand cmd, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(cmd);
        var userId = currentUser.GetUserId().ToString();
        if (userId == Guid.Empty.ToString())
        {
            throw new UnauthorizedException("no current user").Localized("Error.NoCurrentUser");
        }

        var channel = ChatChannel.CreateChannel(cmd.Name, cmd.Description, cmd.IsPrivate, userId);
        db.Channels.Add(channel);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return channel.Id;
    }
}
