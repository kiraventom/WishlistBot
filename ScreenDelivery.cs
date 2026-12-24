using Microsoft.EntityFrameworkCore;
using Telegram.Bot.Types;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;

namespace WishlistBot;

internal static class ScreenDelivery
{
    internal static async Task<Message> Run(
        BotMessageSender sender, UserContext context, int userId, BotMessage screen, bool forceNewMessage = false, Func<bool> shouldDeliver = null)
    {
        var user = context.Users.Include(u => u.ListPositions).First(u => u.UserId == userId);

        try
        {
            await screen.Prepare(context, user);
            if (shouldDeliver?.Invoke() == false)
                return null;

            var shouldSendNewMessage = user.LastBotMessageId is null or < 0
                || screen.ForceNewMessage
                || forceNewMessage
                || user.NotifiedSinceLastMessage
                || user.ReceivedBroadcasts.Any(broadcast => broadcast.MessageId == user.LastBotMessageId);

            var delivery = await sender.DeliverScreen(user.TelegramId, user.UserId, user.LastBotMessageId,
                screen.Text, screen.Keyboard.ToInlineKeyboardMarkup(), shouldSendNewMessage,
                clearOldKeyboard: screen is not INotificationMessage);
            screen.ApplyDelivery(user, delivery);
            return delivery;
        }
        catch (Exception exception)
        {
            screen.Logger.Fatal(exception, "Failed to prepare or deliver screen {screen} to [{userId}]", screen.GetType().Name, userId);
            if (screen is INotificationMessage)
                return null;

            throw;
        }
    }
}
