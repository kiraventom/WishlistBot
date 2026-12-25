using Serilog;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;

namespace WishlistBot.BotMessages.Notification;

public class DeleteWishNotificationMessage : BotMessage, INotificationMessage
{
    private readonly DeepLink _links;
    private readonly int _notificationSourceId;
    private readonly string _oldWishName;

    public DeleteWishNotificationMessage(ILogger logger, DeepLink links, int notificationSourceId, string oldWishName) : base(logger)
    {
        _links = links;
        _notificationSourceId = notificationSourceId;
        _oldWishName = oldWishName;
    }

    public DeleteWishNotificationMessage(ILogger logger, DeepLink links, NotificationModel notificationModel) : base(logger)
    {
        _links = links;
        _notificationSourceId = notificationModel.SourceId;
        _oldWishName = notificationModel.GetExtraString();
    }

    protected override Task InitInternal(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var notificationSource = userContext.Users.First(u => u.UserId == _notificationSourceId);

        Keyboard
            .AddButton<FriendQuery>("Перейти к другу",
                    new QueryParameter(QueryParameterType.UserId, notificationSource.UserId))
            .NewRow()
            .AddButton<MainMenuQuery>("В главное меню");

        Text
            .InlineMention(notificationSource)
            .Italic(" удалил виш '")
            .ItalicBold(_oldWishName)
            .Italic("'!");

        Text.AddNotificationsSettingsLink(_links);

        return Task.CompletedTask;
    }
}
