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
[MessageFor(typeof(SetWishDescriptionQuery))]
public class SetWishDescriptionMessage(ILogger logger) : ViewModelMessage<SetWishDescriptionViewModel>(logger)
{
    protected override Task<SetWishDescriptionViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).First(u => u.UserId == userId);
        var description = user.CurrentWish.Description;
        user.BotState = BotState.ListenForWishDescription;
        return Task.FromResult(new SetWishDescriptionViewModel(description));
    }

    protected override void Render(SetWishDescriptionViewModel viewModel)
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
