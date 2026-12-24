using WishlistBot.BotMessages;
using WishlistBot.Keyboard;
using WishlistBot.Queries.Admin;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class BroadcastsRenderer
{
    private const int ColumnsCount = 1;

    internal static (MessageText Text, BotKeyboard Keyboard) Render(BroadcastsViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        var totalCount = screen.TotalCount;
        if (totalCount != 0)
        {
            var sentBroadcastsCount = screen.SentCount;
            var draftsBroadcastsCount = totalCount - sentBroadcastsCount;

            text.Heading("Broadcasts");

            text.Monospace(sentBroadcastsCount.ToString())
               .Bold(" sent, ")
               .Monospace(draftsBroadcastsCount.ToString())
               .Bold(" drafts");
        }
        else
        {
            text.Heading("No broadcasts");
        }

        var page = screen.Page;
        TextListMessageUtils.AddListControls<BroadcastsQuery, AdminMenuQuery>(keyboard, page, totalCount, "Страница");

        if (page.Count != 0)
        {
            text.Table(table =>
            {
                table
                    .Header("Рассылка")
                    .Align(TableAlign.Left);

                // Над страницей — сколько рассылок осталось до неё, под ней — сколько после
                if (page.PageIndex > 0)
                    TextListMessageUtils.AddRemainingRow(table, RemainingCaption(page.FirstIndex), ColumnsCount);

                foreach (var broadcast in screen.Rows)
                {
                    table.Row(
                        cell => cell.InlineUrl(BroadcastName(broadcast), broadcast.Link));
                }

                var remaining = totalCount - (page.FirstIndex + page.Count);

                if (remaining > 0)
                    TextListMessageUtils.AddRemainingRow(table, RemainingCaption(remaining), ColumnsCount);
            });
        }

        keyboard
           .NewRow()
           .AddButton<BroadcastQuery>("Add new broadcast");

        return (text, keyboard);
    }

    private static string RemainingCaption(int count) =>
        TextListMessageUtils.RemainingCaption(count, PluralUtils.Broadcasts(count));

    private static string BroadcastName(BroadcastListRow broadcast)
    {
        const string pencilEmoji = "\u270f\ufe0f ";
        const string envelopeEmoji = "\u2709\ufe0f ";
        const string trashEmoji = "\U0001f5d1\ufe0f ";

        var name = broadcast.WasSent
            ? envelopeEmoji + broadcast.ShortText
            : pencilEmoji + broadcast.ShortText;

        return broadcast.Deleted ? trashEmoji + name : name;
    }
}
