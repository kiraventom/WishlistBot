using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class NewFriendNotificationRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(NewFriendNotificationViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        keyboard
           .AddButton<FriendQuery>("Перейти к другу",
                                     new QueryParameter(QueryParameterType.UserId, screen.SourceId),
                                     new QueryParameter(QueryParameterType.SetListPageTo, screen.PageIndex))
           .NewRow()
           .AddButton<MainMenuQuery>("В главное меню");

        if (string.IsNullOrEmpty(screen.Tag))
            text.InlineMention(screen.FirstName, screen.TelegramId);
        else
            text.InlineMention(screen.FirstName, screen.Tag);

        text.Italic(" добавил вас в друзья!");

        text.AddNotificationsSettingsLink(screen.SettingsLink);

        return (text, keyboard);
    }
}
