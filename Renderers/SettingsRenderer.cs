using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Settings;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class SettingsRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(SettingsViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        var settingsEnum = screen.Settings;

        text.Heading("Настройки уведомлений");

        // Чекбокс-список: состояние видно галочкой, а название настройки — кнопка в тексте
        // (tg-button), которая переключает флаг. Отдельных кнопок-тумблеров нет.
        var settings = new (SettingsEnum Flag, bool IsEnabled, string Name)[]
        {
            (SettingsEnum.ReceiveFriendWishNotifications, settingsEnum.HasFlag(SettingsEnum.ReceiveFriendWishNotifications),
                "Сообщать мне об изменениях вишлистов друзей"),
            (SettingsEnum.NewFriendNotifications, settingsEnum.HasFlag(SettingsEnum.NewFriendNotifications),
                "Сообщать, когда меня добавляют в друзья"),
            (SettingsEnum.SendNotifications, settingsEnum.HasFlag(SettingsEnum.SendNotifications),
                "Сообщать друзьям об изменениях моего вишлиста"),
            (SettingsEnum.BirthdayNotifications, settingsEnum.HasFlag(SettingsEnum.BirthdayNotifications),
                "Напоминать о днях рождения друзей"),
            (SettingsEnum.WishlistCleanupNotifications, settingsEnum.HasFlag(SettingsEnum.WishlistCleanupNotifications),
                "Напоминать о чистке вишлиста после праздников"),
            (SettingsEnum.WishlistFillNotifications, settingsEnum.HasFlag(SettingsEnum.WishlistFillNotifications),
                "Напоминать заполнить вишлист перед праздником"),
        };

        text.TaskList(
            settings.Length,
            index => settings[index].IsEnabled,
            (line, index) => line.Button(settings[index].Name, keyboard.AddTextButton<SettingsQuery>(
                parameters: new QueryParameter(QueryParameterType.SetSettingsTo, (long)(settingsEnum ^ settings[index].Flag)))));

        keyboard.AddButton<MainMenuQuery>("В главное меню");

        return (text, keyboard);
    }
}
