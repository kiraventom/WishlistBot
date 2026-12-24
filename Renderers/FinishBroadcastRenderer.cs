using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class FinishBroadcastRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(FinishBroadcastViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        keyboard.AddButton<BroadcastQuery>("Back to broadcast");

        text.Italic("Broadcast started");

        return (text, keyboard);
    }
}
