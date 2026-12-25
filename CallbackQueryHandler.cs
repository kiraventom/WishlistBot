using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using WishlistBot.Extra;
using WishlistBot.Model.User;
using WishlistBot.Queries;

namespace WishlistBot;

internal class CallbackQueryHandler(
    UserContext userContext, ActionHandler actions, ICallbackAnswerer answers,
    IKeyboardEditor keyboards, KeyboardCleanup keyboard, TimeProvider clock,
    ILogger<CallbackQueryHandler> logger)
{
    public async Task HandleAsync(CallbackQuery callbackQuery, CancellationToken cancellationToken)
    {
        var sender = callbackQuery.From!;

        var isNewUser = userContext.Users.All(u => u.TelegramId != sender.Id);
        var user = userContext.GetOrAddUser(sender.Id, sender.FirstName, sender.Username);
        user.LastActivityAt = clock.GetUtcNow().UtcDateTime;

        logger.LogInformation("Received callback query [{callbackQueryId}] with data '{data}' on message [{messageId}] from user [{userId}] '{firstname}'{newUser}", callbackQuery.Id, callbackQuery.Data, callbackQuery.Message?.MessageId, user.UserId, user.FirstName, isNewUser ? " (new user)" : string.Empty);

        if (callbackQuery.Message is null || callbackQuery.Message.MessageId < user.LastBotMessageId)
        {
            if (callbackQuery.Message is { } oldMessage)
                await keyboards.ClearKeyboard(user.TelegramId, oldMessage.MessageId, cancellationToken: cancellationToken);
            await answers.AnswerCallbackQuery(callbackQuery.Id, "Управление из старых сообщений не\u00a0поддерживается.\nИспользуйте последнее сообщение или\u00a0отправьте\u00a0/start", showAlert: true, cancellationToken: cancellationToken);
            logger.LogWarning("Attempt to use old message [{oldMessageId}] (last is [{lastMessageId}]. Cleared the keyboard and showed alert to user [{userId}]", callbackQuery.Message?.MessageId, user.LastBotMessageId, user.UserId);
            return;
        }

        if (callbackQuery.Data is null)
        {
            logger.LogWarning("Callback query [{callbackQueryId}] does not contain data", callbackQuery.Id);
            return;
        }

        // Данные tg-кнопок в тексте приходят HTML-экранированными ('&' → '&amp;'),
        // поэтому и сверка с разрешёнными запросами, и разбор параметров — по
        // расэкранированному виду
        var callbackData = QueryUtils.NormalizeCallbackData(callbackQuery.Data);

        if (callbackData != callbackQuery.Data)
            logger.LogDebug("Normalized callback data '{raw}' to '{normalized}'", callbackQuery.Data, callbackData);

        if (!string.IsNullOrEmpty(user.AllowedQueries))
        {
            var allowedQueries = user.AllowedQueries.Split(';');
            if (!allowedQueries.Contains(callbackData))
            {
                logger.LogWarning("Unexpected query [{queryId}] '{query}', allowed queries: '{allowed}'", callbackQuery.Id, callbackData, user.AllowedQueries);
                await answers.AnswerCallbackQuery(callbackQuery.Id, "Произошла ошибка.\nИспользуйте\u00a0команду\u00a0/start и напишите разработчику\n(контакт в профиле бота)", showAlert: true, cancellationToken: cancellationToken);
                return;
            }
        }

        user.LastQueryId = callbackQuery.Id;
        await actions.ExecuteAsync(user, callbackData, callbackData, cancellationToken);
        keyboard.Prepare(userContext, user);
    }
}
