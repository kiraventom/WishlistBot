using WishlistBot.Keyboard;
using WishlistBot.Model;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal sealed class SetWishLinksRenderer
{
    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(SetWishLinksViewModel viewModel)
    {
        var renderer = new SetWishLinksRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(SetWishLinksViewModel viewModel)
    {
        var links = viewModel.Links;

        if (links.Count == 0)
        {
            Text.Verbatim("Пришлите ссылки одним сообщением:")
               .BlockBreak().Italic("(Некорректные ссылки будут проигнорированы)");
        }
        else
        {
            Text.Bold("Текущие ссылки:");

            var linksJoined = string.Join("\n", links);

            // Длинный список идёт моноширинным (monospace сохраняет ссылку как есть),
            // короткий — обычным текстом, рядом с ним кнопка «Скопировать»
            if (linksJoined.Length >= MessageText.MaxCopyTextLength)
            {
                Text.Bullets(links.Count, (line, index) => line.Monospace(links[index]));
            }
            else
            {
                Text.Verbatim(" ").CopyButton("Скопировать", linksJoined);
                Text.Bullets(links.Count, (line, index) => line.Verbatim(links[index]));
            }

            // Убрать ссылки можно в окне виша («Удалить» у поля), здесь только правка
            Text.BlockBreak().Verbatim("Пришлите новые ссылки:");
        }

        Keyboard
           .NewRow()
           .AddButton<EditWishQuery>("Отмена");
    }
}
