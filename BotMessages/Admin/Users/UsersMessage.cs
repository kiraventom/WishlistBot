using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Model.User;
using WishlistBot.Queries.Admin;
using WishlistBot.Queries.Admin.Users;
using WishlistBot.QueryParameters;
using WishlistBot.Text;

namespace WishlistBot.BotMessages.Admin.Users;

[AllowedListPositions(ListPosition.AdminUserPage)]
[AllowedTypes(QueryParameterType.SetListPageTo)]
[MessageFor(typeof(UsersQuery))]
public class UsersMessage(ILogger logger) : BotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = UsersRenderer.Render(UsersScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
