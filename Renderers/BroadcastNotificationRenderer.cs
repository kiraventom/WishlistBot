using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class BroadcastNotificationRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(BroadcastNotificationViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        keyboard.AddButton<MainMenuQuery>("В главное меню", QueryParameter.ForceNewMessage);

        text.Media(screen.MediaKey);

        // Текст рассылки многострочный, а курсив через пустую строку не тянется:
        // подчёркивания уехали бы в текст пользователям
        text.Bold("Рассылка от разработчика:")
            .LineBreak()
            .ItalicMultiline(screen.Text);

        return (text, keyboard);
    }
}
