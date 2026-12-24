using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class DeleteBroadcastScreenCommand
{
    internal static DeleteBroadcastViewModel Execute(UserContext userContext, QueryParameterCollection parameters)
    {
        parameters.Peek(QueryParameterType.SetBroadcastTo, out var broadcastId);

        var broadcastToDelete = userContext.Broadcasts.First(b => b.BroadcastId == broadcastId);
        broadcastToDelete.Deleted = true;

        var recepientIds = userContext.Users.AsNoTracking().Select(c => c.UserId).ToList();

        // Удаление идёт через ту же очередь, что и доставка: по строке на получателя
        NotificationService.Instance.EnqueueBroadcastDelete(userContext, broadcastToDelete.BroadcastId, recepientIds);

        return new() { CommonParameters = parameters.ToString() };
    }
}
