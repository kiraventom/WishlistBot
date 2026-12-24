using WishlistBot.QueryParameters;
using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class MergedNotificationsRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(MergedNotificationsViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        text.Heading("\U0001f514 Уведомления");
        text.Bullets(screen.Items.Count, (line, index) => AppendItem(line, screen.Items[index]));

        if (screen.Items.Count != 0)
        {
            text.AddNotificationsSettingsLink(screen.SettingsLink);
            keyboard.AddButton<MainMenuQuery>("В главное меню");
        }

        return (text, keyboard);
    }

    private static void AppendItem(MessageText text, MergedNotificationRow item)
    {
        switch (item.Type)
        {
            case NotificationMessageType.NewFriend:
                text.InlineUrl(item.FirstName, item.FriendLink)
                    .Italic(" добавил вас в друзья!");
                break;

            case NotificationMessageType.NewWish:
                Mention(text, item)
                    .Italic(" добавил новый виш '")
                    .InlineUrl(item.WishName, item.WishLink)
                    .Italic("'!");
                break;

            case NotificationMessageType.WishEdit:
                Mention(text, item)
                    .Italic(" изменил ")
                    .Italic(DescribeChanges(item.Changes))
                    .Italic(" у виша '")
                    .InlineUrl(item.WishName, item.WishLink)
                    .Italic("'!");
                break;

            case NotificationMessageType.WishDelete:
                // Виша больше нет, вести некуда: имя друга остаётся упоминанием
                Mention(text, item)
                    .Italic(" удалил виш '")
                    .ItalicBold(item.OldWishName)
                    .Italic("'!");
                break;

            case NotificationMessageType.WishPermanent:
                Mention(text, item)
                    .Italic(" сделал виш ")
                    .InlineUrl(item.WishName, item.WishLink)
                    .Italic(" постоянным!");
                break;
        }
    }

    private static string DescribeChanges(WishPropertyType wishPropertyType)
    {
        var changedItemsNames = new List<string>();

        if (wishPropertyType.HasFlag(WishPropertyType.Name))
            changedItemsNames.Add("название");

        if (wishPropertyType.HasFlag(WishPropertyType.Description))
            changedItemsNames.Add("описание");

        if (wishPropertyType.HasFlag(WishPropertyType.Media))
            changedItemsNames.Add("фото");

        if (wishPropertyType.HasFlag(WishPropertyType.Links))
            changedItemsNames.Add("ссылки");

        return changedItemsNames.Count switch
        {
            0 => "виш",
            1 => changedItemsNames.Single(),
            _ => string.Join(", ", changedItemsNames.SkipLast(1)) + $" и {changedItemsNames.Last()}",
        };
    }
    private static MessageText Mention(MessageText text, MergedNotificationRow item) =>
        string.IsNullOrEmpty(item.Tag)
            ? text.InlineMention(item.FirstName, item.TelegramId)
            : text.InlineMention(item.FirstName, item.Tag);
}
