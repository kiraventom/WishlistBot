using WishlistBot.Keyboard;
using WishlistBot.Queries.Admin.Users;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class UserAdminRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(UserAdminViewModel target)
    {
        var keyboard = BotKeyboard.FromParameters(target.CommonParameters);
        var text = new MessageText();

        text.Heading($"Пользователь {target.UserId}");

        // Карточка — таблица «поле → значение»: в MarkdownV2 это был список строк
        // с моноширинными значениями, в котором ничего не найти глазами
        text.Table(table =>
        {
            table
                .Header("Поле", "Значение")
                .Align(TableAlign.Left, TableAlign.Left);

            table.Row("TelegramId", cell =>
            {
                cell.Monospace(target.TelegramId.ToString()).Verbatim(" ");
                if (string.IsNullOrEmpty(target.Tag))
                    cell.InlineMention("link", target.TelegramId);
                else
                    cell.InlineMention("link", target.Tag);
            });
            table.Row("FirstName", cell => cell.Monospace(target.FirstName));
            table.Row("SubscribeId", cell => cell.Monospace(target.SubscribeId));

            if (target.Tag is not null)
                table.Row("Tag", cell => cell.Monospace(target.Tag));

            table.Row("IsAdmin", cell => cell.Monospace(target.IsAdmin.ToString()));
            table.Row("BotState", cell => cell.Monospace(target.BotState.ToString()));
            table.Row("LastQueryId", cell => cell.Monospace(target.LastQueryId));

            if (target.LastBotMessageId is not null)
                table.Row("LastBotMessageId", cell => cell.Monospace(target.LastBotMessageId.Value.ToString()));

            table.Row("CurrentWish", cell => cell.Monospace(target.CurrentWishName ?? "null"));
            table.Row("Wishes", cell => cell
                .Monospace(target.WishesCount.ToString())
                .Verbatim(" (")
                .Spoiler(target.VisibleClaimsCount.ToString())
                .Verbatim(" claimed)"));
            table.Row("Friends", cell => cell.Monospace(target.FriendsCount.ToString()));
            table.Row("ClaimedWishes", cell => cell.Monospace(target.ClaimedWishesCount.ToString()));
            table.Row("Send", cell => cell.Monospace(target.SendNotifications.ToString()));
            table.Row("Receive", cell => cell.Monospace(target.ReceiveWishNotifications.ToString()));
            table.Row("NewFriend", cell => cell.Monospace(target.NewFriendNotifications.ToString()));
            table.Row("Birthday", cell =>
            {
                if (target.Birthday is not { } birthday)
                    cell.Monospace("null");
                else if (birthday.BirthDate is { } birthDate)
                    cell.Date(birthDate, "d", birthDate.ToString("dd.MM.yyyy"));
                else
                    cell.Monospace($"{birthday} (без года)");
            });
            table.Row("Notes", cell => cell.Monospace(target.Notes ?? "null"));
        });

        // Длинные технические поля — под спойлер: они нужны редко, но место занимают всегда
        text.Details("QueryParams и AllowedQueries", body => body
            .Bold("QueryParams: ").Monospace(target.QueryParams).LineBreak()
            .Bold("AllowedQueries: ").Monospace(target.AllowedQueries));

        if (target.Previous is { } previous)
            keyboard.AddButton<UserQuery>($"\u2b05\ufe0f {previous.Number}", new QueryParameter(QueryParameterType.UserId, previous.UserId));

        keyboard.AddButton<UsersQuery>("Назад");

        if (target.Next is { } next)
            keyboard.AddButton<UserQuery>($"{next.Number} \u27a1\ufe0f", new QueryParameter(QueryParameterType.UserId, next.UserId));

        return (text, keyboard);
    }
}
