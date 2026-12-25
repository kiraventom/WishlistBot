using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WishlistBot.Extra;
using WishlistBot.Listeners;
using WishlistBot.Model.User;

namespace WishlistBot;

internal class MessageHandler(
    UserContext userContext, ActionHandler actionHandler, IEnumerable<IListener> listeners,
    TimeProvider clock, ILogger<MessageHandler> logger)
{
    public async Task<HandleResult> HandleAsync(Message message, CancellationToken cancellationToken)
    {
        if (UpdateFilter.IsIgnorable(message))
        {
            logger.LogDebug("Ignoring service/bot message [{messageId}] in chat [{chatId}]", message.MessageId, message.Chat.Id);
            return false;
        }

        var sender = message.From!;

        var isNewUser = userContext.Users.All(u => u.TelegramId != sender.Id);
        var user = userContext.GetOrAddUser(sender.Id, sender.FirstName, sender.Username);
        user.LastActivityAt = clock.GetUtcNow().UtcDateTime;

        logger.LogInformation("Received message [{messageId}] with text '{text}' from user [{userId}] '{firstname}'{newUser}", message.MessageId, message.Text, user.UserId, user.FirstName, isNewUser ? " (new user)" : string.Empty);

        // First handle commands, so /start will always work even if listener is active
        var botCommand = message.Entities?.FirstOrDefault(e => e.Type == MessageEntityType.BotCommand);
        if (botCommand is not null)
        {
            var result = await actionHandler.ExecuteAsync(user, message.Text.Substring(botCommand.Offset, botCommand.Length), message.Text, cancellationToken);
            if (result.Success)
                return result;
        }

        // If message did not contain command, send it to listeners
        foreach (var listener in listeners)
        {
            var result = await listener.HandleMessageAsync(message, userContext, user.UserId, cancellationToken);
            if (result.Success)
                return result;
        }

        return false;
    }
}
