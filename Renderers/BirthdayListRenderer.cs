using WishlistBot.BotMessages.Friends;
using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class BirthdayListRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(BirthdayListViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        text.Heading("Дни рождения друзей в ближайшие 30 дней");

        text.Table(table =>
        {
            FriendBirthdayLine.AddColumns(table);

            for (var i = 0; i < screen.Friends.Count; ++i)
                FriendBirthdayLine.AppendRow(table, screen.Friends[i]);
        });

        text.AddNotificationsSettingsLink(screen.SettingsLink);

        keyboard
            .AddButton<MyFriendsQuery>("К друзьям")
            .NewRow()
            .AddButton<MainMenuQuery>("В главное меню");

        return (text, keyboard);
    }
}
