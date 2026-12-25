using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WishlistBot.Actions;
using WishlistBot.Extra;
using WishlistBot.Listeners;
using WishlistBot.Model.User;
using WishlistBot.Queries;

namespace WishlistBot;

internal sealed class MessageHandler(
    UserContext userContext, ActionHandler actionHandler, IEnumerable<IListener> listeners,
    TimeProvider clock, ILogger<MessageHandler> logger)
{
    public async Task<HandleResult> HandleAsync(Message message, CancellationToken cancellationToken)
    {
        if (UpdateFilter.IsIgnorable(message))
        {
            logger.LogDebug("Ignoring service/bot message [{messageId}] in chat [{chatId}]", message.MessageId, message.Chat.Id);
            return false;
        }

        var sender = message.From!;

        var isNewUser = userContext.Users.All(u => u.TelegramId != sender.Id);
        var user = userContext.GetOrAddUser(sender.Id, sender.FirstName, sender.Username);
        user.LastActivityAt = clock.GetUtcNow().UtcDateTime;

        logger.LogInformation("Received message [{messageId}] with text '{text}' from user [{userId}] '{firstname}'{newUser}", message.MessageId, message.Text, user.UserId, user.FirstName, isNewUser ? " (new user)" : string.Empty);

        // First handle commands, so /start will always work even if listener is active
        var botCommand = message.Entities?.FirstOrDefault(e => e.Type == MessageEntityType.BotCommand);
        if (botCommand is not null)
        {
            var result = await actionHandler.ExecuteAsync(user, message.Text.Substring(botCommand.Offset, botCommand.Length), message.Text, cancellationToken);
            if (result.Success)
                return result;
        }

        // If message did not contain command, send it to listeners
        foreach (var listener in listeners)
        {
            var result = await listener.HandleMessageAsync(message, userContext, user.UserId, cancellationToken);
            if (result.Success)
                return result;
        }

        return false;
    }
}

internal sealed class CallbackQueryHandler(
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

internal sealed class ActionHandler(
    UserContext userContext, ActionFactory actions, ILogger<ActionHandler> logger)
{
    public async Task<HandleResult> ExecuteAsync(UserModel user, string actionText, string fullText, CancellationToken cancellationToken)
    {
        var action = actions.Find(actionText);
        if (action is null)
        {
            logger.LogWarning("Action '{actionText}' does not match any of actions: [ {actions} ]", actionText, string.Join(", ", actions.Names));
            return false;
        }

        await action.ExecuteAsync(userContext, user, fullText, cancellationToken);
        return new HandleResult { Success = true, Cleanup = action.ShouldCleanup(fullText) };
    }
}
