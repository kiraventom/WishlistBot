using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class SetProfileNotesRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(SetProfileNotesViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        if (string.IsNullOrWhiteSpace(screen.Notes))
        {
            text.Verbatim("Введите текст заметок ").Italic("(например: \"размер одежды M, увлекаюсь warhammer, не ем сладкое\")").Verbatim(":");
        }
        else
        {
            text.Bold("Текущие заметки:");

            // Копирование — кнопкой в тексте: кнопки в клавиатуре забирают место
            // у «Отмены» и расходятся с остальными окнами правки
            if (screen.Notes.Length < MessageText.MaxCopyTextLength)
                text.Verbatim(" ").CopyButton("Скопировать", screen.Notes);

            if (screen.Notes.Length >= MessageText.MaxCopyTextLength)
            {
                text.BlockBreak().Monospace(screen.Notes);
            }
            else
            {
                text.Quote(screen.Notes);
            }

            text.BlockBreak().Verbatim("Введите новое значение:");
        }

        keyboard
           .NewRow()
           .AddButton<EditProfileQuery>("Отмена");

        return (text, keyboard);
    }
}
