using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class WishPermanentNotificationRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(WishPermanentNotificationViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        if (string.IsNullOrEmpty(screen.Tag))
            text.InlineMention(screen.FirstName, screen.TelegramId);
        else
            text.InlineMention(screen.FirstName, screen.Tag);

        text.Italic(" сделал виш ")
           .ItalicBold(screen.WishName)
           .Italic(" постоянным!");

        text.AddNotificationsSettingsLink(screen.SettingsLink);

        keyboard
           .AddButton<ShowWishQuery>("Перейти к вишу",
                                     new QueryParameter(QueryParameterType.UserId, screen.SourceId),
                                     new QueryParameter(QueryParameterType.WishId, screen.WishId))
           .NewRow()
           .AddButton<MainMenuQuery>("В главное меню");

        return (text, keyboard);
    }
}
