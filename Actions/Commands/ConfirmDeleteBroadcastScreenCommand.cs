using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class ConfirmDeleteBroadcastScreenCommand
{
    internal static ConfirmDeleteBroadcastViewModel Execute(UserContext userContext, QueryParameterCollection parameters)
    {
        parameters.Peek(QueryParameterType.SetBroadcastTo, out var broadcastId);

        var broadcast = userContext.Broadcasts.AsNoTracking().First(b => b.BroadcastId == broadcastId);
        var receiversCount = userContext.Users
            .AsNoTracking()
            .Include(c => c.ReceivedBroadcasts)
            .Count(u => u.ReceivedBroadcasts.Any());

        return new(broadcast.GetShortText(), receiversCount) { CommonParameters = parameters.ToString() };
    }
}
