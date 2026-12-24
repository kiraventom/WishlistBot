using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.QueryParameters;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Text;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

[ChildMessage(typeof(EditWishMessage))]
[MessageFor(typeof(SetWishLinksQuery))]
public class SetWishLinksMessage(ILogger logger) : ViewModelMessage<SetWishLinksViewModel>(logger)
{
    protected override Task<SetWishLinksViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).ThenInclude(w => w.Links).First(u => u.UserId == userId);
        var links = user.CurrentWish.Links.Select(link => link.Url).ToArray();
        user.BotState = BotState.ListenForWishLinks;
        return Task.FromResult(new SetWishLinksViewModel(links));
    }

    protected override void Render(SetWishLinksViewModel viewModel)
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
