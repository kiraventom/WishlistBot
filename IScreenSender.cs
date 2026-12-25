using Telegram.Bot.Types;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;

namespace WishlistBot;

public interface IScreenSender
{
    Task<Message> SendOrEdit(UserContext userContext, int userId, BotMessage botMessage,
        bool forceNewMessage = false, CancellationToken cancellationToken = default);
}
