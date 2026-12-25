using WishlistBot.Model.User;

namespace WishlistBot.Extra;

/// <summary>Заявка принадлежит транзакции обновления до её успешного завершения.</summary>
public class KeyboardCleanup(KeyboardCleanupQueue queue)
{
    private KeyboardJob? _pending;

    public void Prepare(UserContext userContext, UserModel user)
    {
        if (user.LastBotMessageId is not { } lastMessage)
            return;

        var extra = userContext.UserExtra.FirstOrDefault(e => e.UserId == user.UserId);
        if (extra is null)
        {
            extra = new UserExtraModel { UserId = user.UserId };
            userContext.UserExtra.Add(extra);
            userContext.SaveChanges();
        }

        if (!extra.KeyboardCleaned)
            _pending = new KeyboardJob(user.UserId, user.TelegramId, extra.LastCleanedMessageId ?? lastMessage);
    }

    public void Publish()
    {
        if (_pending is not { } job)
            return;

        queue.Enqueue(job);
        _pending = null;
    }
}
