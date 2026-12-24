using WishlistBot.BotMessages;
using WishlistBot.Keyboard;
using WishlistBot.Queries.Admin;
using WishlistBot.Queries.Admin.Users;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class UsersRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(UsersViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        text.Heading("Users menu");
        TextListMessageUtils.AddListControls<UsersQuery, AdminMenuQuery>(keyboard, screen.Page, screen.TotalCount, null);
        if (screen.Page.Count == 0)
            return (text, keyboard);

        text.Table(table =>
        {
            table
                .Header("Пользователь", "Виши", "Друзья")
                .Align(TableAlign.Left, TableAlign.Left, TableAlign.Right);

            foreach (var user in screen.Rows)
                AddUserRow(table, user);
        });

        return (text, keyboard);
    }

    private static void AddUserRow(TableBuilder table, AdminUserRow user)
    {
        table.Row(
            cell => cell.InlineUrl(user.FirstName, user.Link),
            cell => cell
                .Verbatim($"{user.Wishes} (")
                .Spoiler(user.Claimed.ToString())
                .Verbatim(")"),
            cell => cell.Verbatim(user.Friends.ToString()));
    }
}
