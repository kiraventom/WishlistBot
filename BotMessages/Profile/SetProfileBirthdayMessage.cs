using Serilog;
using WishlistBot.QueryParameters;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Queries.Profile;
using WishlistBot.Text;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.Profile;

[ChildMessage(typeof(EditProfileMessage))]
[MessageFor(typeof(SetProfileBirthdayQuery))]
public class SetProfileBirthdayMessage(ILogger logger) : ViewModelMessage<SetProfileBirthdayViewModel>(logger)
{
    protected override Task<SetProfileBirthdayViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.Profile).First(u => u.UserId == userId);
        parameters.Pop(QueryParameterType.UserId, out _);
        user.BotState = BotState.ListenForBirthday;
        return Task.FromResult(new SetProfileBirthdayViewModel(user.Profile.Birthday?.ToString()));
    }

    protected override void Render(SetProfileBirthdayViewModel viewModel)
    {
        if (viewModel.BirthdayText is not { } birthdayString)
        {
            Text.Verbatim("Укажите дату рождения в формате ").Monospace("ДД.ММ.ГГГГ")
                .LineBreak()
                .Italic("Пример: 08.04.1998");
        }
        else
        {
            Text
               .Bold("Указанная дата рождения: ").Monospace(birthdayString)
               .Verbatim(" ").CopyButton("Скопировать", birthdayString)
               .BlockBreak().Verbatim("Введите новое значение:");
        }

        Keyboard
           .NewRow()
           .AddButton<EditProfileQuery>("Отмена");
    }
}


