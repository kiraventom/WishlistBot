using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class DeleteBroadcastRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(DeleteBroadcastViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        keyboard.AddButton<BroadcastsQuery>("Back to broadcasts");

        text.Italic("Broadcast deletion started");
        return (text, keyboard);
    }
}
