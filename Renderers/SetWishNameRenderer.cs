using WishlistBot.Keyboard;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal sealed class SetWishNameRenderer
{
    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(SetWishNameViewModel viewModel)
    {
        var renderer = new SetWishNameRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(SetWishNameViewModel viewModel)
    {
        if (viewModel.LimitReached)
        {
            Text
               .Bold($"В вишлисте уже {WishLimits.MaxWishes} вишей — это предел.")
               .BlockBreak()
               .Verbatim("Удалите что-нибудь, чтобы добавить новое.");

            Keyboard.AddButton<CompactListQuery>("К вишам");

            return;
        }

        if (viewModel.IsNewWish)
        {
            Text.Verbatim("Укажите краткое название виша:");
            Keyboard.AddButton<CompactListQuery>("Отмена");
        }
        else
        {
            Text
               .Bold("Текущее название виша: ")
               .Monospace(viewModel.CurrentName);

            if (viewModel.CurrentName.Length < MessageText.MaxCopyTextLength)
                Text.Verbatim(" ").CopyButton("Скопировать", viewModel.CurrentName);

            Text.BlockBreak().Verbatim("Укажите новое название виша:");

            Keyboard.NewRow().AddButton<EditWishQuery>("Отмена");
        }
    }
}
