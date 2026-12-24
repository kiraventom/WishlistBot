using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

[ChildMessage(typeof(ConfirmDeleteBroadcastMessage))]
[MessageFor(typeof(DeleteBroadcastQuery))]
public class DeleteBroadcastMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = DeleteBroadcastRenderer.Render(DeleteBroadcastScreenCommand.Execute(userContext, parameters));
        return Task.CompletedTask;
    }
}
