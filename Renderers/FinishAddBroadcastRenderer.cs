using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class FinishAddBroadcastRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(FinishAddBroadcastViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        text.Bold("Broadcast created");

        keyboard
            .AddButton<BroadcastQuery>("To broadcast", new QueryParameter(QueryParameterType.SetBroadcastTo, screen.BroadcastId))
            .NewRow()
            .AddButton<BroadcastsQuery>("To broadcasts");

        return (text, keyboard);
    }
}
