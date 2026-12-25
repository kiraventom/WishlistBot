namespace WishlistBot;

public interface IKeyboardEditor
{
    Task ClearKeyboard(long chatId, long telegramMessageId, bool suppressLog = false,
        CancellationToken cancellationToken = default);
}
