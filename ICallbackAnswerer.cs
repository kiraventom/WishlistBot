namespace WishlistBot;

public interface ICallbackAnswerer
{
    Task AnswerCallbackQuery(string callbackQueryId, string text, bool showAlert = false,
        CancellationToken cancellationToken = default);
}
