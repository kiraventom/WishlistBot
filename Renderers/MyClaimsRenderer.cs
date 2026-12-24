using WishlistBot.BotMessages;
using WishlistBot.BotMessages.Friends;
using WishlistBot.Keyboard;
using WishlistBot.Media;
using WishlistBot.Queries;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class MyClaimsRenderer
{
    private const int ColumnsCount = 3;

    internal static (MessageText Text, BotKeyboard Keyboard) Render(MyClaimsViewModel screen)
    {
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        var text = new MessageText().Heading("Ваши брони");
        var page = screen.Page;
        TextListMessageUtils.AddListControls<MyClaimsQuery, MainMenuQuery>(keyboard, page, screen.TotalCount, "Страница");

        if (page.Count == 0)
            return (text, keyboard);

        text.Table(table =>
        {
            table
                .Header("Друг", "Виш", FriendBirthdayLine.BirthdayColumn)
                .Align(TableAlign.Left, TableAlign.Left, TableAlign.Left);

            // Над страницей — сколько броней осталось до неё, под ней — сколько после
            if (page.PageIndex > 0)
                TextListMessageUtils.AddRemainingRow(table, RemainingCaption(page.FirstIndex), ColumnsCount);

            foreach (var claimedWish in screen.Rows)
            {
                var avatarEmojiId = claimedWish.AvatarEmojiId;
                table.Row(
                    cell =>
                    {
                        cell.AvatarEmoji(avatarEmojiId, AvatarPackService.FallbackEmoji);

                        if (!string.IsNullOrEmpty(avatarEmojiId))
                            cell.Verbatim(" ");

                        if (string.IsNullOrEmpty(claimedWish.Tag))
                            cell.InlineMention(claimedWish.OwnerName, claimedWish.TelegramId);
                        else
                            cell.InlineMention(claimedWish.OwnerName, claimedWish.Tag);
                    },
                    cell => cell.InlineUrl(claimedWish.WishName, claimedWish.WishLink),
                    cell => FriendBirthdayLine.AddBirthdayCell(cell, claimedWish.Birthday, screen.Today));
            }

            var remaining = screen.TotalCount - (page.FirstIndex + page.Count);

            if (remaining > 0)
                TextListMessageUtils.AddRemainingRow(table, RemainingCaption(remaining), ColumnsCount);
        });

        return (text, keyboard);
    }

    private static string RemainingCaption(int count) =>
        TextListMessageUtils.RemainingCaption(count, PluralUtils.Claims(count));
}
