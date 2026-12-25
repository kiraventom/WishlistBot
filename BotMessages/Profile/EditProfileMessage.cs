using Serilog;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Queries.Profile;
using WishlistBot.Text;

namespace WishlistBot.BotMessages.Profile;

[AllowedTypes(QueryParameterType.ShowHelp, QueryParameterType.ClearWishProperty)]
[MessageFor(typeof(EditProfileQuery))]
public class EditProfileMessage(ILogger logger, DeepLink links, TimeProvider clock) : BotMessage(logger)
{
    private const string EditCaption = "Изменить";
    private const string DeleteCaption = "Удалить";

    protected override Task InitInternal(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var users = userContext.Users.Include(u => u.Profile);
        var sender = users.First(u => u.UserId == userId);

        // 🗑 рядом с заметками: чистим их и рисуем экран заново
        if (parameters.Pop(QueryParameterType.ClearWishProperty))
            sender.Profile.Notes = null;

        if (parameters.Pop(QueryParameterType.ShowHelp))
        {
            AlertText = "Заметки видят друзья в вашем профиле.\n\n" +
                        "Здесь можно указать размер одежды, общие интересы, пожелания " +
                        "или просто написать какую-то чушь";
        }

        Keyboard.InitCommonParameters(parameters);

        // Из reply-кнопок остаётся только «Назад»: всё остальное — в тексте
        Keyboard.AddButton<MainMenuQuery>("Назад");

        Text.Heading("Профиль");

        // Дата рождения: значение через tg-time, справа — правка или «Указать»
        Text.Verbatim("\U0001f4c5 ").Bold("Дата рождения: ");

        if (sender.Profile.Birthday is { } birthday)
        {
            if (birthday.BirthDate is { } birthDate)
                Text.Date(birthDate, "d", birthDate.ToString("dd.MM.yyyy")).Verbatim(" ");
            else
                Text.Verbatim($"{RussianDate.DayMonth(birthday.InYear(clock.GetLocalNow().DateTime.Year))} ");

            Text.Button(EditCaption, Keyboard.AddTextButton<SetProfileBirthdayQuery>());
        }
        else
        {
            Text.Verbatim("Не указана ");
            Text.Button("Указать", Keyboard.AddTextButton<SetProfileBirthdayQuery>());
        }

        // Заметки: кнопки справа от двоеточия, сам текст — цитатой ниже
        Text.BlockBreak().Verbatim("\u270d\ufe0f ").Bold("Заметки: ");

        if (string.IsNullOrWhiteSpace(sender.Profile.Notes))
        {
            Text.Verbatim("Не указаны ");
            Text.Button("Указать", Keyboard.AddTextButton<SetProfileNotesQuery>());
            Text.Verbatim(" ").Button("Что это?", Keyboard.AddTextButton<EditProfileQuery>(parameters: QueryParameter.ShowHelp), style: "primary");
        }
        else
        {
            Text.Button(EditCaption, Keyboard.AddTextButton<SetProfileNotesQuery>());
            Text.Verbatim(" ").Button(DeleteCaption,
                Keyboard.AddTextButton<EditProfileQuery>(parameters: new QueryParameter(QueryParameterType.ClearWishProperty, (int)WishPropertyType.Description)));

            Text.BlockBreak();
            Text.Quote(sender.Profile.Notes);
        }

        Text.Divider();

        // Ссылка на вишлист — та же строка, что в главном меню: подпись + кнопка,
        // которая копирует ссылку в буфер
        Text.Verbatim("Ссылка на вишлист: ");
        Text.CopyButton("\U0001f517 Скопировать", links.GetSubscribeLink(sender));

        return Task.CompletedTask;
    }
}
