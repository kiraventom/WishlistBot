using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

[ChildMessage(typeof(BroadcastMessage))]
[MessageFor(typeof(ConfirmDeleteBroadcastQuery))]
public class ConfirmDeleteBroadcastMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = ConfirmDeleteBroadcastRenderer.Render(ConfirmDeleteBroadcastScreenCommand.Execute(userContext, parameters));
        return Task.CompletedTask;
    }
}
