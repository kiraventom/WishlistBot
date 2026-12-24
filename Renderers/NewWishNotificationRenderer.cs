using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class NewWishNotificationRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(NewWishNotificationViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        keyboard
           .AddButton<ShowWishQuery>("Перейти к вишу",
                                     new QueryParameter(QueryParameterType.UserId, screen.SourceId),
                                     new QueryParameter(QueryParameterType.WishId, screen.WishId),
                                     new QueryParameter(QueryParameterType.SetListPageTo, screen.PageIndex))
           .NewRow()
           .AddButton<MainMenuQuery>("В главное меню");

        if (string.IsNullOrEmpty(screen.Tag))
            text.InlineMention(screen.FirstName, screen.TelegramId);
        else
            text.InlineMention(screen.FirstName, screen.Tag);

        text.Italic(" добавил новый виш '")
           .ItalicBold(screen.WishName)
           .Italic("'!");

        text.AddNotificationsSettingsLink(screen.SettingsLink);

        return (text, keyboard);
    }
}
