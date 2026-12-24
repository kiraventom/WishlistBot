using Serilog;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;

namespace WishlistBot.BotMessages;

[AllowedTypes(QueryParameterType.UserId)]
public abstract class UserBotMessage(ILogger logger) : BotMessage(logger)
{
    protected internal static (UserModel sender, UserModel target) GetSenderAndTarget(IQueryable<UserModel> users, int userId, QueryParameterCollection parameters)
    {
        var sender = users.First(u => u.UserId == userId);

        parameters.Peek(QueryParameterType.UserId, out var targetUserId);
        var targetUser = users.FirstOrDefault(u => u.UserId == targetUserId);

        if (targetUser is null)
            targetUser = sender;

        return (sender, targetUser);
    }
}

