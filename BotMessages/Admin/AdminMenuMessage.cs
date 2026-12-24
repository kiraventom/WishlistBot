using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.ViewModels;
using Serilog;
using WishlistBot.Queries.Admin;
using WishlistBot.Model.User;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.Queries.Admin.Users;
using WishlistBot.QueryParameters;

namespace WishlistBot.BotMessages.Admin;

[MessageFor(typeof(AdminMenuQuery))]
public class AdminMenuMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = StaticScreenRenderer.Render(StaticScreenCommand.Execute(StaticScreenKind.AdminMenu, parameters));
        return Task.CompletedTask;
    }
}
