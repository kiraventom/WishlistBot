using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using WishlistBot.BotMessages;
using WishlistBot.Media;
using WishlistBot.Model.User;

namespace WishlistBot.Notification;

internal sealed class NotificationDelivery(
    UserContext db,
    IScreenSender sender,
    MessageFactory factory,
    ITelegramBotClient client,
    TimeProvider clock,
    MediaStorage media,
    ILogger<NotificationDelivery> logger)
{
    private static readonly TimeSpan IdleThreshold = TimeSpan.FromMinutes(NotificationDispatchService.IdleMinutes);

    public async Task<bool> TryDeliver(int recepientId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var lastActivity = await db.Users
            .Where(user => user.UserId == recepientId)
            .Select(user => user.LastActivityAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastActivity is { } activity && activity > utcNow - IdleThreshold)
            return false;

        var queued = await db.PendingNotifications
            .Where(pending => pending.RecepientId == recepientId)
            .OrderBy(pending => pending.PendingNotificationId)
            .ToListAsync(cancellationToken);

        if (queued.Count == 0)
            return false;

        try
        {
            await Deliver(recepientId, queued, cancellationToken);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            // Строки не трогаем: попробуем на следующем тике.
            logger.LogError(e, "Failed to deliver notifications of user [{userId}]", recepientId);
            return false;
        }

        db.PendingNotifications.RemoveRange(queued);
        await db.SaveChangesAsync(cancellationToken);
        await PruneDeliveredNotifications(queued, cancellationToken);

        try
        {
            await media.FlushAfterCommitAsync(db, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Post-delivery media work failed for user {UserId}", recepientId);
        }
        return true;
    }

    /// <summary>
    /// Запись-источник (<see cref="NotificationModel"/>) живёт, пока о ней помнит хоть одна
    /// строка очереди: у одного события бывает несколько получателей.
    /// </summary>
    private async Task PruneDeliveredNotifications(IReadOnlyList<PendingNotificationModel> delivered, CancellationToken cancellationToken)
    {
        var notificationIds = delivered
            .Where(item => item.NotificationId is not null)
            .Select(item => item.NotificationId!.Value)
            .Distinct()
            .ToList();

        if (notificationIds.Count == 0)
            return;

        foreach (var notificationId in notificationIds)
        {
            if (await db.PendingNotifications.AnyAsync(item => item.NotificationId == notificationId, cancellationToken))
                continue;

            if (await db.Notifications.FirstOrDefaultAsync(row => row.NotificationId == notificationId, cancellationToken) is { } notification)
                db.Notifications.Remove(notification);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task Deliver(int recepientId, IReadOnlyList<PendingNotificationModel> queued, CancellationToken cancellationToken)
    {
        var recepient = await db.Users
            .Include(user => user.Settings)
            .Include(user => user.ReceivedBroadcasts)
            .FirstAsync(user => user.UserId == recepientId, cancellationToken);

        // События друзей глушатся по категориям: «добавил в друзья» — своей настройкой,
        // всё про виши друзей — своей. Настройки независимые, склейка общая: порядок
        // пунктов остаётся тем же, что и в очереди.
        var events = queued
            .Where(item => item.Type <= PendingNotificationType.WishPermanent)
            .Where(item => IsFriendEventEnabled(recepient.Settings, item.Type))
            .ToList();

        var background = queued.Where(item => item.Type > PendingNotificationType.WishPermanent).ToList();

        var delivered = false;

        if (events.Count != 0)
            delivered |= await DeliverEvents(recepient, events, cancellationToken);

        foreach (var item in background)
            delivered |= await DeliverBackground(recepient, item, cancellationToken);

        if (!delivered)
            return;

        // Следующий экран уйдёт новым сообщением, чтобы в «All» он оказался под уведомлением
        recepient.NotifiedSinceLastMessage = true;
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Какое событие друзей какой настройкой глушится. «Добавил в друзья» вынесен
    /// отдельно: раньше он выключался заодно с уведомлениями о вишах друзей.
    /// </summary>
    private static bool IsFriendEventEnabled(SettingsModel settings, PendingNotificationType type) => type switch
    {
        PendingNotificationType.NewFriend => settings.NewFriendNotifications,
        _ => settings.ReceiveFriendWishNotifications,
    };

    private async Task<bool> DeliverEvents(UserModel recepient, IReadOnlyList<PendingNotificationModel> events, CancellationToken cancellationToken)
    {
        if (events.Count == 1)
        {
            if (await BuildEventMessage(events[0], cancellationToken) is not { } single)
                return false;

            return await Send(recepient, single, cancellationToken);
        }

        var merged = factory.Merged(events);
        await merged.Init(db, recepient);

        if (merged.ItemsCount == 0)
            return false;

        return await Send(recepient, merged, cancellationToken);
    }

    private async Task<BotMessage> BuildEventMessage(PendingNotificationModel pending, CancellationToken cancellationToken)
    {
        if (pending.Type == PendingNotificationType.NewFriend)
        {
            if (!int.TryParse(pending.Payload, out var sourceId))
                return null;

            return factory.NewFriend(sourceId);
        }

        var notification = await db.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == pending.NotificationId, cancellationToken);

        if (notification is null)
            return null;

        return notification.Type switch
        {
            NotificationMessageType.NewWish => factory.NewWish(notification),
            NotificationMessageType.WishEdit => factory.EditWish(notification),
            NotificationMessageType.WishDelete => factory.DeleteWish(notification),
            NotificationMessageType.WishPermanent => factory.WishPermanent(notification),
            _ => null,
        };
    }

    private async Task<bool> DeliverBackground(UserModel recepient, PendingNotificationModel pending, CancellationToken cancellationToken)
    {
        switch (pending.Type)
        {
            case PendingNotificationType.BirthdayDigest:
            {
                if (!recepient.Settings.BirthdayNotifications)
                    return false;

                var friends = await BuildBirthdayDigest(pending, cancellationToken);

                if (friends.Count == 0)
                    return false;

                return await Send(recepient, factory.Birthdays(friends), cancellationToken);
            }

            case PendingNotificationType.WishlistCleanup:
                if (!recepient.Settings.WishlistCleanupNotifications)
                    return false;

                return await Send(recepient, factory.Cleanup(), cancellationToken);

            case PendingNotificationType.WishlistFill:
                if (!recepient.Settings.WishlistFillNotifications)
                    return false;

                if (!int.TryParse(pending.Payload, out var kind))
                    return false;

                return await Send(recepient, factory.Fill((WishlistHolidayKind)kind), cancellationToken);

            case PendingNotificationType.Broadcast:
                return await DeliverBroadcast(recepient, pending, cancellationToken);

            case PendingNotificationType.BroadcastDelete:
                return await DeleteBroadcast(recepient, pending, cancellationToken);

            default:
                return false;
        }
    }

    /// <summary>
    /// Админская рассылка. Настройки уведомлений её не касаются: это сообщение от
    /// разработчика, а не событие друзей. Если рассылку удалили, пока она стояла в очереди,
    /// ничего не отправляем.
    /// </summary>
    private async Task<bool> DeliverBroadcast(UserModel recepient, PendingNotificationModel pending, CancellationToken cancellationToken)
    {
        if (!int.TryParse(pending.Payload, out var broadcastId))
            return false;

        var broadcast = await db.Broadcasts.AsNoTracking()
            .FirstOrDefaultAsync(b => b.BroadcastId == broadcastId, cancellationToken);

        if (broadcast is null || broadcast.Deleted)
            return false;

        var message = factory.Broadcast(broadcastId);
        var sent = await sender.SendOrEdit(db, recepient.UserId, message, forceNewMessage: true, cancellationToken: cancellationToken);

        if (sent is null)
            return false;

        recepient.ReceivedBroadcasts.Add(new ReceivedBroadcastModel
        {
            BroadcastId = broadcastId,
            MessageId = sent.MessageId,
        });

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Sent broadcast [{broadcastId}] to [{userId}], messageId [{messageId}]",
            broadcastId, recepient.UserId, sent.MessageId);

        return true;
    }

    /// <summary>
    /// Убирает доставленную рассылку из чата получателя. Ничего не отправляет, поэтому
    /// и не помечает пользователя как «получившего уведомление».
    /// </summary>
    private async Task<bool> DeleteBroadcast(UserModel recepient, PendingNotificationModel pending, CancellationToken cancellationToken)
    {
        if (!int.TryParse(pending.Payload, out var broadcastId))
            return false;

        var received = recepient.ReceivedBroadcasts.FirstOrDefault(item => item.BroadcastId == broadcastId);

        if (received is null)
            return false;

        try
        {
            await client.DeleteMessage(chatId: recepient.TelegramId, messageId: received.MessageId, cancellationToken: cancellationToken);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Failed to delete broadcast message [{messageId}]: {error}", received.MessageId, e.Message);
        }

        recepient.ReceivedBroadcasts.Remove(received);
        await db.SaveChangesAsync(cancellationToken);

        return false;
    }

    /// <summary>
    /// Дайджест восстанавливается по id друзей из очереди: за время ожидания кто-то мог
    /// потерять день рождения из окна, таких просто не показываем.
    /// </summary>
    private async Task<List<FriendBirthday>> BuildBirthdayDigest(PendingNotificationModel pending, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(pending.Payload))
            return [];

        var friendIds = pending.Payload
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(int.Parse)
            .ToList();

        if (friendIds.Count == 0)
            return [];

        var friends = await db.Users
            .Include(user => user.Profile)
            .Include(user => user.Wishes)
            .Where(user => friendIds.Contains(user.UserId))
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

        return BirthdayUtils.SortByUpcomingBirthday(friends, today)
            .Where(friend => friend.DaysUntil is { } daysUntil && daysUntil <= BirthdayNotificationService.DaysAhead)
            .ToList();
    }

    private async Task<bool> Send(UserModel recepient, BotMessage message, CancellationToken cancellationToken)
    {
        var sent = await sender.SendOrEdit(db, recepient.UserId, message, forceNewMessage: true, cancellationToken: cancellationToken);
        return sent is not null;
    }
}
