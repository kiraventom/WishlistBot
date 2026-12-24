using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class FinishBroadcastScreenCommand
{
    internal static FinishBroadcastViewModel Execute(UserContext userContext, QueryParameterCollection parameters, ILogger logger)
    {
        parameters.Peek(QueryParameterType.SetBroadcastTo, out var broadcastId);

        var broadcastToSend = userContext.Broadcasts.First(b => b.BroadcastId == broadcastId);
        broadcastToSend.DateTimeSent = DateTime.Now;

        // Кто уже получил — пропускаем: так работает кнопка «Send to N users» у отправленной рассылки
        var recepientIds = userContext.Users
            .Where(user => !user.ReceivedBroadcasts.Any(received => received.BroadcastId == broadcastToSend.BroadcastId))
            .AsNoTracking()
            .Select(user => user.UserId)
            .ToList();

        // Дальше рассылку разносит NotificationDispatchService — как и остальные уведомления,
        // с отложенной доставкой и паузой между получателями
        NotificationService.Instance.EnqueueBroadcast(userContext, broadcastToSend.BroadcastId, recepientIds);

        logger.Information("Queued broadcast [{id}] for {count} recepients", broadcastId, recepientIds.Count);

        return new() { CommonParameters = parameters.ToString() };
    }
}
