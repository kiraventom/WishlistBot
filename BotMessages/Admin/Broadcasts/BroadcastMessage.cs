using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Notification;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

[AllowedTypes(QueryParameterType.SetBroadcastTo, QueryParameterType.CancelJob)]
[ChildMessage(typeof(BroadcastsMessage))]
[MessageFor(typeof(BroadcastQuery))]
public class BroadcastMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = BroadcastRenderer.Render(BroadcastScreenCommand.Execute(Logger, userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
