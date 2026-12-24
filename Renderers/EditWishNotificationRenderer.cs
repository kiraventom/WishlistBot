using WishlistBot.BotMessages.Notification;
using WishlistBot.Keyboard;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class EditWishNotificationRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(EditWishNotificationViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        keyboard
           .AddButton<ShowWishQuery>("Перейти к вишу",
                                     new QueryParameter(QueryParameterType.UserId, screen.SourceId),
                                     new QueryParameter(QueryParameterType.WishId, screen.WishId),
                                     new QueryParameter(QueryParameterType.SetListPageTo, screen.PageIndex))
           .NewRow()
           .AddButton<MainMenuQuery>("В главное меню");

        var changedItemsNames = new List<string>();

        if (screen.Changes.HasFlag(WishPropertyType.Name))
            changedItemsNames.Add("название");

        if (screen.Changes.HasFlag(WishPropertyType.Description))
            changedItemsNames.Add("описание");

        if (screen.Changes.HasFlag(WishPropertyType.Media))
            changedItemsNames.Add("фото");

        if (screen.Changes.HasFlag(WishPropertyType.Links))
            changedItemsNames.Add("ссылки");

        var changedItemsText = changedItemsNames.Count switch
        {
            0 => throw new NotSupportedException($"WishPropertyType value '{screen.Changes}' is not supported"),
            1 => changedItemsNames.Single(),
            _ => string.Join(", ", changedItemsNames.SkipLast(1)) + $" и {changedItemsNames.Last()}",
        };

        if (string.IsNullOrEmpty(screen.Tag))
            text.InlineMention(screen.FirstName, screen.TelegramId);
        else
            text.InlineMention(screen.FirstName, screen.Tag);

        text.Italic(" изменил ")
           .ItalicBold(changedItemsText)
           .Italic(" у виша '")
           .ItalicBold(screen.WishName)
           .Italic("'!");

        text.AddNotificationsSettingsLink(screen.SettingsLink);

        return (text, keyboard);
    }
}
