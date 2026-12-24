using WishlistBot.Keyboard;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class FriendRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(FriendViewModel screen)
    {
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        var body = new MessageText();

        if (screen.Profile is not { } target)
        {
            body.Bold("Профиль не найден");
            body.BlockBreak().Italic("Возможно, пользователь удалил аккаунт или ссылка устарела");
            keyboard.AddButton<MainMenuQuery>("В главное меню");
            return (body, keyboard);
        }

        const string gift = "\U0001f381 ";

        if (target.WishesCount != 0)
        {
            // Страницу не передаём: вишлист открывается на той, где зритель его оставил
            keyboard
               .AddButton<CompactListQuery>($"Открыть вишлист ({gift.Trim()} {target.WishesCount})")
               .NewRow();
        }

        const string link = "\U0001f517";

        keyboard.AddButton<MyFriendsQuery>("К друзьям");

        // Имя — заголовком экрана: в MarkdownV2 заголовков не было, имя было просто жирным.
        // Кнопка дружбы живёт в тексте, справа от имени: красная «Удалить из друзей»,
        // зелёная «Добавить в друзья». В клавиатуре её нет — там остаются только действия
        // экрана («Открыть вишлист», «К друзьям»).
        if (target.IsSelf)
        {
            body.Heading("Это вы");
        }
        else
        {
            body.Heading(text =>
            {
                if (string.IsNullOrEmpty(target.Tag))
                    text.InlineMention(target.FirstName, target.TelegramId);
                else
                    text.InlineMention(target.FirstName, target.Tag);
                text.Verbatim(" ");

                if (target.IsFriend)
                    text.Button("Удалить из друзей", keyboard.AddTextButton<ConfirmRemoveFriendQuery>(), style: "danger");
                else
                    text.Button("Добавить в друзья", keyboard.AddTextButton<AddFriendQuery>(), style: "success");
            });
        }

        // Аватарка — картинкой под заголовком, как фото виша в окне виша. Нет аватарки
        // (или блоб ещё не сохранён) — блока просто не будет
        body.Media(target.MediaKey);

        const string calendar = "\U0001f4c5 ";
        const string writingHand = "\u270d\ufe0f ";

        // Плашка показывается всегда: иначе у профиля без заметок и ДР получается
        // слишком узкое сообщение и кнопки не помещаются в один ряд
        body.Verbatim(calendar).Bold("Дата рождения: ");

        if (target.Birthday is not { } birthday)
        {
            body.Verbatim("не указана");
        }
        else
        {
            // Год рождения известен — показываем саму дату рождения через tg-time.
            // Год скрыт — день и месяц текстом: подставить туда ближайший ДР значило бы
            // показать чужой год в строке «дата рождения».
            if (birthday.BirthDate is { } birthDate)
                body.Date(birthDate, "d", birthDate.ToString("dd.MM.yyyy"));
            else
                body.Verbatim(RussianDate.DayMonth(birthday.NextBirthday));

            var relativeText = BirthdayUtils.DescribeDaysUntil(birthday.DaysUntil);

            // Тот же формат, что в списке друзей и дайджесте: «32 года через 113 дней»;
            // без года рождения — без возраста
            body.Italic(line => line
                .Verbatim(birthday.NextAge is { } years ? $" ({years} {PluralUtils.Years(years)} " : " (")
                .RelativeDate(birthday.NextBirthday, relativeText)
                .Verbatim(")"));
        }

        if (target.Notes != null)
        {
            body.BlockBreak().Verbatim(writingHand).Bold("Заметки:").BlockBreak();
            body.Quote(target.Notes);
        }

        // Футер: ссылка на вишлист с кнопкой копирования
        body.Divider();
        body.Verbatim("Ссылка на вишлист: ");
        body.CopyButton($"{link} Скопировать", target.SubscribeLink);

        // Если виши есть — их количество показано на кнопке «Открыть вишлист»
        if (target.WishesCount == 0)
        {
            body.BlockBreak()
               .Verbatim(gift)
               .Bold("Вишей в вишлисте: ")
               .Monospace(target.WishesCount.ToString());
        }

        return (body, keyboard);
    }
}
