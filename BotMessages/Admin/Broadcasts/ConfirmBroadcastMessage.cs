using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

[ChildMessage(typeof(BroadcastMessage))]
[MessageFor(typeof(ConfirmBroadcastQuery))]
public class ConfirmBroadcastMessage(ILogger logger) : BotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = ConfirmBroadcastRenderer.Render(ConfirmBroadcastScreenCommand.Execute(userContext, parameters));
        return Task.CompletedTask;
    }
}
