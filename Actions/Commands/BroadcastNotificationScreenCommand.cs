using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class BroadcastNotificationScreenCommand
{
    internal static BroadcastNotificationViewModel Execute(UserContext userContext, QueryParameterCollection parameters, int broadcastId)
    {
        var broadcast = userContext.Broadcasts.AsNoTracking().First(b => b.BroadcastId == broadcastId);

        return new(broadcast.MediaKey, broadcast.Text) { CommonParameters = parameters.ToString() };
    }
}
