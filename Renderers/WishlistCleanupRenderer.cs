using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class WishlistCleanupRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard, string ToastText) Render(WishlistCleanupViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        text
            .Verbatim("Возможно, в вашем ")
            .InlineUrl("вишлисте", screen.WishlistLink)
            .Verbatim(" есть что-то, что вам уже подарили. ")
            .InlineUrl("Взглянете", screen.WishlistLink);

        if (screen.SnoozeLink is not null)
        {
            text.Verbatim(" или ").InlineUrl("напомнить завтра", screen.SnoozeLink);
        }

        text.Verbatim("?");

        text.AddNotificationsSettingsLink(screen.SettingsLink);

        keyboard.AddButton<MainMenuQuery>("Главное меню");

        return (text, keyboard, screen.Toast);
    }
}
