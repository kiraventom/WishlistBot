using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.QueryParameters;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

[ChildMessage(typeof(EditWishMessage))]
[MessageFor(typeof(SetWishMediaQuery))]
public class SetWishMediaMessage(ILogger logger) : ViewModelMessage<SetWishMediaViewModel>(logger)
{
    protected override Task<SetWishMediaViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).First(u => u.UserId == userId);
        var mediaKey = user.CurrentWish.MediaKey;
        user.BotState = BotState.ListenForWishMedia;
        return Task.FromResult(new SetWishMediaViewModel(mediaKey));
    }

    protected override void Render(SetWishMediaViewModel viewModel)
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
