using WishlistBot.BotMessages;
using Serilog;
using Telegram.Bot;
using Telegram.Bot.Types;
using WishlistBot.BotMessages.Admin.Broadcasts;
using WishlistBot.Media;
using WishlistBot.Model;
using WishlistBot.Model.User;

namespace WishlistBot.Listeners;

public class AdminMessagesListener(ILogger logger, IScreenSender sender, MessageFactory messages, MediaStorage media) : IListener
{
    public async Task<HandleResult> HandleMessageAsync(Message message, UserContext userContext, int userId, CancellationToken cancellationToken = default)
    {
        var user = userContext.Users.First(u => u.UserId == userId);
        switch (user.BotState)
        {
            case BotState.ListenForBroadcast:
                await HandleBroadcastAsync(userContext, message, user, cancellationToken);
                break;

            default:
                return false;
        }

        return true;
    }

    private async Task HandleBroadcastAsync(UserContext userContext, Message message, UserModel user, CancellationToken cancellationToken)
    {
        var text = message.Text ?? message.Caption;
        var photo = message.Photo.Largest();

        if (string.IsNullOrEmpty(text))
        {
            logger.Warning("Received no text, ignoring");
            return;
        }

        if (message.MediaGroupId is not null)
            logger.Warning("Media groups are not supported, ignoring other photos");

        var broadcast = new BroadcastModel()
        {
            Text = text,
            MediaKey = photo is null ? null : await media.RegisterAsync(photo)
        };

        await SendFinishAddBroadcastMessage(userContext, user, broadcast, cancellationToken);
    }

    private async Task SendFinishAddBroadcastMessage(UserContext userContext, UserModel user, BroadcastModel broadcast, CancellationToken cancellationToken)
    {
        var message = messages.FinishAddBroadcast(broadcast);
        await sender.SendOrEdit(userContext, user.UserId, message, forceNewMessage: true, cancellationToken: cancellationToken);
    }
}
