using WishlistBot.BotMessages;
using WishlistBot.BotMessages.Friends;
using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class MyFriendsRenderer
{
    private const int ColumnsCount = 3;

    internal static (MessageText Text, BotKeyboard Keyboard) Render(MyFriendsViewModel screen)
    {
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        var text = new MessageText();
        var (totalCount, page, _, _) = screen;

        if (totalCount == 0)
        {
            const string downArrow = "\u2b07\ufe0f";
            const string link = "\U0001f517";

            text
                .Bold("У вас пока нет друзей :(")
                .LineBreak()
                .Italic($"Пригласите друзей, прислав им ссылку на свой вишлист {downArrow}");

            keyboard.AddCopyTextButton($"{link} Ссылка на вишлист", screen.SubscribeLink);

            keyboard.NewRow();
        }
        else
        {
            text.Heading("Ваши друзья");
        }

        TextListMessageUtils.AddListControls<MyFriendsQuery, MainMenuQuery>(
            keyboard, page, totalCount, "Страница");

        if (page.Count != 0)
        {
            text.Table(table =>
            {
                FriendBirthdayLine.AddColumns(table);

                // Над страницей — сколько друзей осталось до неё, под ней — сколько после
                if (page.PageIndex > 0)
                    TextListMessageUtils.AddRemainingRow(table, RemainingCaption(page.FirstIndex), ColumnsCount);

                foreach (var friend in screen.Friends)
                    FriendBirthdayLine.AppendRow(table, friend);

                var remaining = totalCount - (page.FirstIndex + page.Count);

                if (remaining > 0)
                    TextListMessageUtils.AddRemainingRow(table, RemainingCaption(remaining), ColumnsCount);
            });
        }

        return (text, keyboard);
    }

    private static string RemainingCaption(int count) =>
        TextListMessageUtils.RemainingCaption(count, PluralUtils.Friends(count));
}
