using WishlistBot.Keyboard;
using WishlistBot.Model;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal sealed class SetWishPriceRenderer
{
    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(SetWishPriceViewModel viewModel)
    {
        var renderer = new SetWishPriceRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(SetWishPriceViewModel viewModel)
    {
        if (viewModel.PriceRange != Price.NotSet)
            Text.Bold("Текущая цена: ").Monospace(MessageTextUtils.PriceToString(viewModel.PriceRange)).LineBreak();

        Text.Verbatim("Укажите примерную цену виша:");
    }
}
