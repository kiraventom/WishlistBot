using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class ConfirmDeleteBroadcastRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(ConfirmDeleteBroadcastViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        keyboard
           .AddButton<DeleteBroadcastQuery>()
           .NewRow()
           .AddButton<BroadcastQuery>("Cancel");

        text.Italic("Delete broadcast \"")
           .Monospace(screen.ShortText)
           .Italic("\"")
           .ItalicBold(" for ")
           .ItalicBold(screen.ReceiversCount.ToString())
           .ItalicBold(" users?");

        return (text, keyboard);
    }
}
