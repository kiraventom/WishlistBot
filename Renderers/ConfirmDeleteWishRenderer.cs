using WishlistBot.Keyboard;
using WishlistBot.Queries.EditWish;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class ConfirmDeleteWishRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(ConfirmDeleteWishViewModel screen)
    {
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        var text = new MessageText();

        keyboard
           .AddButton<DeleteWishQuery>()
           .NewRow()
           .AddButton<EditWishQuery>("\u274c Отмена");

        if (screen.HasVisibleClaim)
        {
            text.ItalicBold("\u203c\ufe0f Будьте осторожны! Кто-то забронировал этот виш! \u203c\ufe0f").BlockBreak();
        }

        text.Italic("Действительно удалить виш \"")
           .Monospace(screen.Name)
           .Italic("\"")
           .ItalicBold(" навсегда")
           .Italic("?");

        return (text, keyboard);
    }
}
