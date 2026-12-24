using WishlistBot.Keyboard;
using WishlistBot.Model;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal sealed class SetWishDescriptionRenderer
{
    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(SetWishDescriptionViewModel viewModel)
    {
        var renderer = new SetWishDescriptionRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(SetWishDescriptionViewModel viewModel)
    {
        if (viewModel.Description is null)
        {
            Text.Verbatim("Укажите подробное описание виша:");
        }
        else
        {
            Text.Bold("Текущее описание виша:");

            if (viewModel.Description.Length < MessageText.MaxCopyTextLength)
                Text.Verbatim(" ").CopyButton("Скопировать", viewModel.Description);

            if (viewModel.Description.Length >= MessageText.MaxCopyTextLength)
            {
                Text.BlockBreak().Monospace(viewModel.Description);
            }
            else
            {
                Text.Quote(viewModel.Description);
            }

            // Убрать описание можно в окне виша («Удалить» у поля), здесь только правка
            Text.BlockBreak().Verbatim("Укажите новое описание:");
        }

        Keyboard
           .NewRow()
           .AddButton<EditWishQuery>("Отмена");
    }
}
