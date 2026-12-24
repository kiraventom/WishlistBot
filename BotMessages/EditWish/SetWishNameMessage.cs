using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.QueryParameters;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Queries;
using WishlistBot.Text;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

[ChildMessage(typeof(EditWishMessage))]
[AllowedTypes(QueryParameterType.ForceNewWish)]
[MessageFor(typeof(SetWishNameQuery))]
public class SetWishNameMessage(ILogger logger) : ViewModelMessage<SetWishNameViewModel>(logger)
{
    protected override Task<SetWishNameViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users
            .Include(u => u.CurrentWish)
            .Include(u => u.Wishes)
            .First(u => u.UserId == userId);

        var forceNewWish = parameters.Pop(QueryParameterType.ForceNewWish);

        // Предел вишей проверяем здесь, а не только отсутствием кнопки в меню:
        // старое сообщение с кнопкой живёт долго, и кап через него не обойти
        var isNewWish = forceNewWish || user.CurrentWish is null;
        if (isNewWish && WishLimits.IsFull(user.Wishes.Count))
        {
            user.BotState = BotState.Default;
            user.CurrentWish = null;
            return Task.FromResult(new SetWishNameViewModel(true, false, null));
        }

        if (isNewWish)
            user.CurrentWish = null;

        user.BotState = BotState.ListenForWishName;
        return Task.FromResult(new SetWishNameViewModel(false, isNewWish, user.CurrentWish?.Name));
    }

    protected override void Render(SetWishNameViewModel viewModel)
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
