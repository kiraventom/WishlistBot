using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.Queries.Profile;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class EditProfileRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard, string AlertText) Render(EditProfileViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        var alert = screen.ShowHelp
            ? "Заметки видят друзья в вашем профиле.\n\n" +
              "Здесь можно указать размер одежды, общие интересы, пожелания " +
              "или просто написать какую-то чушь"
            : null;

        // Из reply-кнопок остаётся только «Назад»: всё остальное — в тексте
        keyboard.AddButton<MainMenuQuery>("Назад");

        text.Heading("Профиль");

        // Дата рождения: значение через tg-time, справа — правка или «Указать»
        text.Verbatim("\U0001f4c5 ").Bold("Дата рождения: ");

        if (screen.Birthday is { } birthday)
        {
            if (birthday.BirthDate is { } birthDate)
                text.Date(birthDate, "d", birthDate.ToString("dd.MM.yyyy")).Verbatim(" ");
            else
                text.Verbatim($"{RussianDate.DayMonth(birthday.InYear(screen.CurrentYear))} ");

            text.Button("Изменить", keyboard.AddTextButton<SetProfileBirthdayQuery>());
        }
        else
        {
            text.Verbatim("Не указана ");
            text.Button("Указать", keyboard.AddTextButton<SetProfileBirthdayQuery>());
        }

        // Заметки: кнопки справа от двоеточия, сам текст — цитатой ниже
        text.BlockBreak().Verbatim("\u270d\ufe0f ").Bold("Заметки: ");

        if (string.IsNullOrWhiteSpace(screen.Notes))
        {
            text.Verbatim("Не указаны ");
            text.Button("Указать", keyboard.AddTextButton<SetProfileNotesQuery>());
            text.Verbatim(" ").Button("Что это?", keyboard.AddTextButton<EditProfileQuery>(parameters: QueryParameter.ShowHelp), style: "primary");
        }
        else
        {
            text.Button("Изменить", keyboard.AddTextButton<SetProfileNotesQuery>());
            text.Verbatim(" ").Button("Удалить",
                keyboard.AddTextButton<EditProfileQuery>(parameters: new QueryParameter(QueryParameterType.ClearWishProperty, (int)WishPropertyType.Description)));

            text.BlockBreak();
            text.Quote(screen.Notes);
        }

        text.Divider();

        // Ссылка на вишлист — та же строка, что в главном меню: подпись + кнопка,
        // которая копирует ссылку в буфер
        text.Verbatim("Ссылка на вишлист: ");
        text.CopyButton("\U0001f517 Скопировать", screen.SubscribeLink);

        return (text, keyboard, alert);
    }
}
