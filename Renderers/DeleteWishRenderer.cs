using WishlistBot.Text;
using WishlistBot.Model;
using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using WishlistBot.ViewModels;

using WishlistBot.BotMessages;
using WishlistBot.Keyboard;

namespace WishlistBot.Renderers;

internal sealed class DeleteWishRenderer
{
    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(DeleteWishViewModel viewModel)
    {
        var renderer = new DeleteWishRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(DeleteWishViewModel viewModel)
    {
        Keyboard.AddButton<CompactListQuery>("Назад к моим вишам");
        if (viewModel.Deleted)
            Text.Italic("Виш удалён!");
    }
}
