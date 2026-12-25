using Microsoft.Extensions.DependencyInjection;
using Serilog;
using WishlistBot.BotMessages.Admin.Broadcasts;
using WishlistBot.BotMessages.Notification;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.Queries.Notification;

namespace WishlistBot.BotMessages;

/// <summary>Каждый показ получает новый экран, в том числе при повторном открытии внутри одного scope.</summary>
public sealed class MessageFactory(IServiceProvider services, RouteCatalog catalog, ILogger logger, DeepLink links, TimeProvider clock)
{
    public T Create<T>() where T : BotMessage => services.GetRequiredService<T>();

    public BotMessage Build(IQuery query, UserContext userContext, string queryId)
    {
        if (query is WishlistCleanupSnoozeQuery)
            return Cleanup(snooze: true);

        if (catalog.Messages.TryGetValue(query.GetType(), out var type))
            return (BotMessage)services.GetRequiredService(type);

        logger.Error("Failed to find message for query [{queryId}]", queryId);
        return Create<InvalidMessage>();
    }

    public WishlistCleanupMessage Cleanup(bool snooze = false) => new(logger, links, clock, snooze);
    public WishlistFillMessage Fill(WishlistHolidayKind kind) => new(logger, links, kind);
    public BirthdayListMessage Birthdays(IReadOnlyList<FriendBirthday> friends) => new(logger, links, friends);
    public MergedNotificationsMessage Merged(IReadOnlyList<PendingNotificationModel> events) => new(logger, links, events);
    public NewFriendNotificationMessage NewFriend(int sourceId) => new(logger, links, clock, sourceId);
    public NewWishNotificationMessage NewWish(NotificationModel notification) => new(logger, links, notification);
    public EditWishNotificationMessage EditWish(NotificationModel notification) => new(logger, links, notification);
    public DeleteWishNotificationMessage DeleteWish(NotificationModel notification) => new(logger, links, notification);
    public WishPermanentNotificationMessage WishPermanent(NotificationModel notification) => new(logger, links, notification);
    public FinishAddBroadcastMessage FinishAddBroadcast(BroadcastModel broadcast) => new(logger, broadcast);
    public BroadcastNotificationMessage Broadcast(int broadcastId) => new(logger, broadcastId);
}
