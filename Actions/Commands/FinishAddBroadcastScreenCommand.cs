using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class FinishAddBroadcastScreenCommand
{
    internal static FinishAddBroadcastViewModel Execute(UserContext userContext, QueryParameterCollection parameters, ILogger logger, BroadcastModel broadcast)
    {
        userContext.Broadcasts.Add(broadcast);
        userContext.SaveChanges();

        logger.Information("Broadcast [{id}] '{text}' and fileId [{fileId}] is added to database", broadcast.BroadcastId, broadcast.Text, broadcast.MediaKey);

        return new(broadcast.BroadcastId) { CommonParameters = parameters.ToString() };
    }
}
