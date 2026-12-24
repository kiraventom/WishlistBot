using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Friends;
using WishlistBot.Queries.Profile;
using WishlistBot.Queries.Settings;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class MainMenuRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(MainMenuViewModel screen)
    {
        var textBuilder = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        const string giftEmoji = "\U0001f381";
        const string mutedBell = "\U0001f515";
        const string plusEmoji = "\u2795";
        const string linkEmoji = "\U0001f517";
        const string lockEmoji = "\U0001F512";
        const string friendsEmoji = "\U0001f465";

        // Виши: пустой вишлист сразу ведёт в окно добавления
        keyboard.NewRow();

        if (screen.WishesCount == 0)
            keyboard.AddButton<SetWishNameQuery>($"{plusEmoji} Добавить виш", QueryParameter.ForceNewWish);
        else
            keyboard.AddButton<CompactListQuery>($"{giftEmoji} Виши ({screen.WishesCount})");

        if (screen.ClaimsCount != 0)
            keyboard.NewRow().AddButton<MyClaimsQuery>($"{lockEmoji} Брони ({screen.ClaimsCount})");

        // Друзья: без друзей вместо списка — «поделиться вишлистом»
        keyboard.NewRow();

        if (screen.FriendsCount == 0)
        {
            keyboard.AddShareButton($"{linkEmoji} Отправить вишлист другу",
$@"
Мой вишлист в Вишлист БОТ:
{screen.SubscribeLink}");
        }
        else
            keyboard.AddButton<MyFriendsQuery>($"{friendsEmoji} Друзья ({screen.FriendsCount})");

        keyboard
           .NewRow()
           .AddButton<EditProfileQuery>()
           .NewRow()
           .AddButton<SettingsQuery>();

        // Приветствие — заголовком экрана
        textBuilder.Heading(text =>
        {
            text.Verbatim("Добро пожаловать в главное меню, ");
            if (string.IsNullOrEmpty(screen.Tag))
                text.InlineMention(screen.FirstName, screen.TelegramId);
            else
                text.InlineMention(screen.FirstName, screen.Tag);
            text.Verbatim("!");
        });

        if (screen.UserId == 100)
            textBuilder.Verbatim("\U0001f3c6").Bold("ПОЛЬЗОВАТЕЛЬ #100").Verbatim("\U0001f3c6").BlockBreak();

        // Подсказка про день рождения ведёт сразу в окно ввода даты, минуя профиль
        if (screen.MissingBirthday)
        {
            textBuilder.Verbatim("\U0001f4c6 Не указана дата рождения ");

            textBuilder.Button("Указать", keyboard.AddTextButton<SetProfileBirthdayQuery>());
        }

        // Статусы выключенных уведомлений: короткая подпись + кнопка «Включить»,
        // которая включает категорию сразу, не открывая настройки
        var mutedStatuses = new List<(SettingsEnum Flag, string Name)>();

        if (!screen.Settings.HasFlag(SettingsEnum.ReceiveFriendWishNotifications))
            mutedStatuses.Add((SettingsEnum.ReceiveFriendWishNotifications, "Уведомления от друзей"));

        if (!screen.Settings.HasFlag(SettingsEnum.NewFriendNotifications))
            mutedStatuses.Add((SettingsEnum.NewFriendNotifications, "Новые друзья"));

        if (!screen.Settings.HasFlag(SettingsEnum.SendNotifications))
            mutedStatuses.Add((SettingsEnum.SendNotifications, "Уведомления друзьям"));

        if (!screen.Settings.HasFlag(SettingsEnum.BirthdayNotifications))
            mutedStatuses.Add((SettingsEnum.BirthdayNotifications, "Напоминания о днях рождения"));

        if (!screen.Settings.HasFlag(SettingsEnum.WishlistCleanupNotifications))
            mutedStatuses.Add((SettingsEnum.WishlistCleanupNotifications, "Напоминание о чистке вишлиста"));

        if (!screen.Settings.HasFlag(SettingsEnum.WishlistFillNotifications))
            mutedStatuses.Add((SettingsEnum.WishlistFillNotifications, "Напоминание заполнить вишлист"));

        if (mutedStatuses.Count != 0)
            textBuilder.BlockBreak();

        var settingsEnum = screen.Settings;

        for (var i = 0; i < mutedStatuses.Count; ++i)
        {
            var (flag, name) = mutedStatuses[i];

            if (i > 0)
                textBuilder.LineBreak();

            textBuilder.Verbatim($"{mutedBell} {name} ");

            textBuilder.Button("Включить", keyboard.AddTextButton<MainMenuQuery>(
                parameters: new QueryParameter(QueryParameterType.SetSettingsTo, (long)(settingsEnum | flag))));
        }

        // Ссылка на вишлист — подписью с кнопкой копирования, за чертой
        textBuilder.Divider();
        textBuilder.Verbatim("Ссылка на вишлист: ");

        textBuilder.CopyButton($"{linkEmoji} Скопировать", screen.SubscribeLink);

        return (textBuilder, keyboard);
    }
}
