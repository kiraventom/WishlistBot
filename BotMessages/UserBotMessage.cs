using Serilog;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;

namespace WishlistBot.BotMessages;

[AllowedTypes(QueryParameterType.UserId)]
public abstract class UserBotMessage(ILogger logger) : BotMessage(logger)
{
    protected (UserModel sender, UserModel target) GetSenderAndTarget(IQueryable<UserModel> users, int userId, QueryParameterCollection parameters) =>
        UserContext.GetSenderAndTarget(users, userId, parameters);
}
