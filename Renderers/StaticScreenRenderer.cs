using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.Queries.Admin.Users;
using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class StaticScreenRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(StaticScreenViewModel screen)
    {
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        var text = new MessageText();

        switch (screen.Kind)
        {
            case StaticScreenKind.Invalid:
                text.Bold("Что-то пошло не так :(")
                    .BlockBreak()
                    .Italic("Попробуйте отправить команду /start и выполнить действие ещё раз.")
                    .LineBreak().Italic("Если проблема повторится, сообщите об этом разработчику");
                break;
            case StaticScreenKind.Help:
                keyboard.AddButton<MainMenuQuery>("В главное меню");
                text.Italic("Ответы на вопросы:")
                    .BlockBreak()
                    .InlineUrl("Перейти", "https://telegra.ph/FAQ-Wishlist-BOT-12-27");
                break;
            case StaticScreenKind.AdminMenu:
                text.Bold("Admin menu");
                keyboard.AddButton<BroadcastsQuery>().NewRow().AddButton<UsersQuery>()
                    .NewRow().AddButton("@admin_state", "Bot state");
                break;
            case StaticScreenKind.FailFriendLink:
                text.Italic("Некорректная ссылка на вишлист :(")
                    .LineBreak()
                    .Italic("Возможно, в ссылке опечатка или она неактуальна");
                keyboard.AddButton<MainMenuQuery>("В главное меню");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(screen));
        }

        return (text, keyboard);
    }
}
