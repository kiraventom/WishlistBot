using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class ConfirmBroadcastScreenCommand
{
    internal static ConfirmBroadcastViewModel Execute(UserContext userContext, QueryParameterCollection parameters)
    {
        parameters.Peek(QueryParameterType.SetBroadcastTo, out var broadcastId);

        var broadcast = userContext.Broadcasts.AsNoTracking().First(b => b.BroadcastId == broadcastId);

        return new(broadcast.MediaKey, broadcast.Text) { CommonParameters = parameters.ToString() };
    }
}
