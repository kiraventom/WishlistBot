using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Model.User;
using WishlistBot.Queries.Admin.Users;
using WishlistBot.QueryParameters;
using WishlistBot.Text;

namespace WishlistBot.BotMessages.Admin.Users;

[ChildMessage(typeof(UsersMessage))]
[MessageFor(typeof(UserQuery))]
public class UserMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = UserAdminRenderer.Render(UserAdminScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
