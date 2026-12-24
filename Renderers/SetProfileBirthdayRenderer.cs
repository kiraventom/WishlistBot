using WishlistBot.Keyboard;
using WishlistBot.Model;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal sealed class SetProfileBirthdayRenderer
{
    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(SetProfileBirthdayViewModel viewModel)
    {
        var renderer = new SetProfileBirthdayRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(SetProfileBirthdayViewModel viewModel)
    {
        if (viewModel.BirthdayText is not { } birthdayString)
        {
            Text.Verbatim("Укажите дату рождения в формате ").Monospace("ДД.ММ.ГГГГ")
                .LineBreak()
                .Italic("Пример: 08.04.1998");
        }
        else
        {
            Text
               .Bold("Указанная дата рождения: ").Monospace(birthdayString)
               .Verbatim(" ").CopyButton("Скопировать", birthdayString)
               .BlockBreak().Verbatim("Введите новое значение:");
        }

        Keyboard
           .NewRow()
           .AddButton<EditProfileQuery>("Отмена");
    }
}
