using WishlistBot.Keyboard;
using WishlistBot.Model;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal sealed class SetWishMediaRenderer
{
    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(SetWishMediaViewModel viewModel)
    {
        var renderer = new SetWishMediaRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(SetWishMediaViewModel viewModel)
    {
        // Кнопки «Удалить» здесь нет: фото убирается в окне виша кнопкой «Удалить» у поля,
        // это окно — только про замену
        Keyboard
           .NewRow()
           .AddButton<EditWishQuery>("Отмена");

        Text.Media(viewModel.MediaKey);

        Text.Verbatim(viewModel.MediaKey is not null ? "Пришлите новое фото:" : "Пришлите фото виша:");
    }
}
