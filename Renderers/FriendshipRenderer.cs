using WishlistBot.Keyboard;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class FriendshipRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(FriendshipViewModel screen)
    {
        var text = new MessageText();
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);

        switch (screen.Action)
        {
            case FriendshipAction.Add:
            case FriendshipAction.AlreadyFriends:
                var already = screen.Action == FriendshipAction.AlreadyFriends;
                text.Italic(already ? "Вы уже друзья с " : "Теперь вы друзья с ");
                Mention(text, screen).Italic(already ? "." : "!");
                keyboard.AddButton<FriendQuery>($"Открыть профиль {screen.FirstName}",
                        new QueryParameter(QueryParameterType.UserId, screen.TargetId))
                    .NewRow().AddButton<MyFriendsQuery>("К друзьям");
                break;
            case FriendshipAction.Missing:
                text.Italic("Некорректная ссылка на вишлист :(");
                keyboard.AddButton<MainMenuQuery>("В главное меню");
                break;
            case FriendshipAction.ConfirmRemove:
                keyboard.AddButton<RemoveFriendQuery>().NewRow().AddButton<FriendQuery>("\u274c Отмена");
                text.Italic("Действительно удалить ");
                Mention(text, screen).Italic(" из друзей?").LineBreak()
                    .ItalicBold("После этого вы больше не будете видеть вишлисты друг друга, а поставленные брони снимутся.");
                break;
            case FriendshipAction.Remove:
                keyboard.AddButton<MyFriendsQuery>("К друзьям");
                text.Italic("Вы удалили ");
                Mention(text, screen).Italic(" из друзей.");
                break;
        }

        return (text, keyboard);
    }

    private static MessageText Mention(MessageText text, FriendshipViewModel screen) =>
        string.IsNullOrEmpty(screen.Tag)
            ? text.InlineMention(screen.FirstName, screen.TelegramId)
            : text.InlineMention(screen.FirstName, screen.Tag);
}
