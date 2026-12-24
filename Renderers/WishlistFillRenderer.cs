using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class WishlistFillRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(WishlistFillViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        text.Verbatim(screen.Kind == WishlistHolidayKind.Birthday
            ? "Уже скоро ваш день рождения! Самое время заполнить "
            : "Уже скоро Новый Год! Самое время заполнить ");

        text
            .InlineUrl("вишлист", screen.WishlistLink)
            .Verbatim("!");

        text.AddNotificationsSettingsLink(screen.SettingsLink);

        keyboard.AddButton<MainMenuQuery>("Главное меню");

        return (text, keyboard);
    }
}
