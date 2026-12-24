using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class ConfirmBroadcastRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(ConfirmBroadcastViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        text.Italic("Are you sure you want to broadcast this?");

        text.Media(screen.MediaKey);

        text.Quote(screen.Text);

        keyboard
           .AddButton<FinishBroadcastQuery>("Send")
           .NewRow()
           .AddButton<BroadcastQuery>("Cancel");

        return (text, keyboard);
    }
}
