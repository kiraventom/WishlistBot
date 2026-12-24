using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

public class BroadcastNotificationMessage : BotMessage, INotificationMessage
{
    private readonly int _broadcastId;

    public BroadcastNotificationMessage(ILogger logger, int broadcastId) : base(logger)
    {
        _broadcastId = broadcastId;
    }

    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = BroadcastNotificationRenderer.Render(BroadcastNotificationScreenCommand.Execute(userContext, parameters, _broadcastId));
        return Task.CompletedTask;
    }
}
