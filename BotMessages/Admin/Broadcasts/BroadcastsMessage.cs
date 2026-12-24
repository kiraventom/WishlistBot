using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Admin;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

[AllowedListPositions(ListPosition.AdminBroadcast)]
[AllowedTypes(QueryParameterType.SetListPageTo)]
[ChildMessage(typeof(AdminMenuMessage))]
[MessageFor(typeof(BroadcastsQuery))]
public class BroadcastsMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = BroadcastsRenderer.Render(BroadcastsScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
