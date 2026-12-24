using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class BroadcastScreenCommand
{
    internal static BroadcastViewModel Execute(ILogger logger, UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        if (parameters.Pop(QueryParameterType.SetBroadcastTo, out var broadcastId))
        {
            var broadcast = userContext.Broadcasts.AsNoTracking().First(b => b.BroadcastId == broadcastId);

            if (parameters.Pop(QueryParameterType.CancelJob))
            {
                // Отменяем то, что ещё не ушло: строки очереди на эту рассылку
                var queued = userContext.PendingNotifications
                    .Where(pending => pending.Type == PendingNotificationType.Broadcast
                        && pending.Payload == broadcast.BroadcastId.ToString())
                    .ToList();

                userContext.PendingNotifications.RemoveRange(queued);
                userContext.SaveChanges();

                logger.Information("Cancelled broadcast [{id}], {count} queued messages dropped", broadcast.BroadcastId, queued.Count);
            }

            var receivedUsersCount = 0;
            var totalUsersCount = 0;
            var queuedCount = 0;

            if (broadcast.DateTimeSent is not null)
            {
                receivedUsersCount =
                    userContext.Users
                    .Include(c => c.ReceivedBroadcasts.Where(b => b.BroadcastId == broadcast.BroadcastId))
                    .Count(u => u.ReceivedBroadcasts.Any());

                totalUsersCount = userContext.Users.Count();

                queuedCount = userContext.PendingNotifications
                    .Count(pending => pending.Type == PendingNotificationType.Broadcast
                        && pending.Payload == broadcast.BroadcastId.ToString());
            }

            return new(new BroadcastDetails(broadcast.BroadcastId, broadcast.Text, broadcast.MediaKey,
                broadcast.DateTimeSent, broadcast.Deleted, receivedUsersCount, totalUsersCount, queuedCount))
            {
                CommonParameters = parameters.ToString()
            };
        }

        var user = userContext.Users.First(u => u.UserId == userId);
        user.BotState = BotState.ListenForBroadcast;
        return new BroadcastViewModel(null) { CommonParameters = parameters.ToString() };
    }
}
