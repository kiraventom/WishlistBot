using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

[ChildMessage(typeof(ConfirmBroadcastMessage))]
[MessageFor(typeof(FinishBroadcastQuery))]
public class FinishBroadcastMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = FinishBroadcastRenderer.Render(FinishBroadcastScreenCommand.Execute(userContext, parameters, Logger));
        return Task.CompletedTask;
    }
}
