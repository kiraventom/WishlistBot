using Serilog;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Polling;
using WishlistBot.Actions;
using WishlistBot.BotMessages;
using WishlistBot.Listeners;
using WishlistBot.Media;
using WishlistBot.Model.User;
using WishlistBot.Extra;
using WishlistBot.Queries;

namespace WishlistBot;

public class TelegramController(ILogger logger, ITelegramBotClient client, BotMessageSender messageSender, IReadOnlyCollection<UserAction> actions, IReadOnlyCollection<IListener> listeners)
{
    private bool _started;

    public void StartReceiving()
    {
        if (_started)
        {
            logger.Error("Tried to start {className} twice", nameof(TelegramController));
            return;
        }

        _started = true;

        var receiverOptions = new ReceiverOptions()
        {
            AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery]
        };

        client.StartReceiving(OnUpdate, OnError, receiverOptions);
        logger.Information("Started listening");
    }

    private async Task OnUpdate(ITelegramBotClient client, Update update, CancellationToken ct)
    {
        logger.Information("Received update: {updateType}", update.Type);

        // Пока экран не ушёл пользователю (и не собрался без ошибок), транзакция не
        // коммитится: любое исключение до или во время сборки/отправки экрана откатывает
        // все правки апдейта — «бронь снялась + ошибка» так больше не выходит
        Exception failure = null;

        using (var userContext = UserContext.Create())
        {
            using (var transaction = userContext.Database.BeginTransaction())
            {
                try
                {
                    if (update.Message is { } message )
                    {
                        var result = await HandleMessageAsync(message, userContext);
                        if (result.Cleanup)
                            await client.DeleteMessage(message.Chat.Id, message.MessageId);
                    }

                    if (update.CallbackQuery is { } callbackQuery)
                        await HandleCallbackQueryAsync(callbackQuery, client, userContext);

                    userContext.SaveChanges();
                    transaction.Commit();
                }
                catch (Exception e)
                {
                    transaction.Rollback();
                    failure = e;
                }
            }
        }

        if (failure is not null)
        {
            logger.Error(failure.ToString());
            await ReportFailureAsync(update);
            return;
        }

        // После коммита: скачать только что загруженные картинки и убрать
        // блобы, на которые больше никто не ссылается. Ошибка тут апдейт уже не
        // откатит — только лог
        try
        {
            await MediaStorage.Instance.FlushAsync();
        }
        catch (Exception e)
        {
            logger.Error(e.ToString());
        }
    }

    /// <summary>
    /// Ответ пользователю, когда апдейт упал: «часики» на кнопке (ответ на callback_query)
    /// и экран «Что-то пошло не так» — новым контекстом и вне транзакции апдейта, чтобы
    /// в него не утекли правки, которые откатились вместе с ней.
    /// </summary>
    private async Task ReportFailureAsync(Update update)
    {
        var callbackQuery = update.CallbackQuery;
        var sender = callbackQuery?.From ?? update.Message?.From;

        if (callbackQuery is not null)
        {
            try
            {
                // Без ответа на нажатие в клиенте до таймаута крутятся «часики»
                await messageSender.AnswerCallbackQuery(callbackQuery.Id, null);
            }
            catch (Exception e)
            {
                logger.Error("Failed to answer callback query [{callbackQueryId}]: {error}", callbackQuery.Id, e.ToString());
            }
        }

        if (sender is null)
            return;

        try
        {
            using var userContext = UserContext.Create();
            using var transaction = userContext.Database.BeginTransaction();

            var user = userContext.GetOrAddUser(sender.Id, sender.FirstName, sender.Username);

            await ScreenDelivery.Run(messageSender, userContext, user.UserId, new InvalidMessage(logger), forceNewMessage: true);

            userContext.SaveChanges();
            transaction.Commit();
        }
        catch (Exception e)
        {
            // Экран ошибки — последняя линия: если не ушёл и он, остаётся только лог
            logger.Fatal("Failed to report failure to [{telegramId}]: {error}", sender.Id, e.ToString());
        }
    }

    private async Task<HandleResult> HandleMessageAsync(Message message, UserContext userContext)
    {
        if (UpdateFilter.IsIgnorable(message))
        {
            logger.Debug("Ignoring service/bot message [{messageId}] in chat [{chatId}]", message.MessageId, message.Chat.Id);
            return false;
        }

        var sender = message.From!;

        var isNewUser = userContext.Users.All(u => u.TelegramId != sender.Id);
        var user = userContext.GetOrAddUser(sender.Id, sender.FirstName, sender.Username);
        TouchActivity(user);

        logger.Information("Received message [{messageId}] with text '{text}' from user [{userId}] '{firstname}'{newUser}", message.MessageId, message.Text, user.UserId, user.FirstName, isNewUser ? " (new user)" : string.Empty);

        // First handle commands, so /start will always work even if listener is active
        var botCommand = message.Entities?.FirstOrDefault(e => e.Type == MessageEntityType.BotCommand);
        if (botCommand is not null)
        {
            var result = await HandleBotCommandAsync(userContext, user, botCommand, message.Text);
            if (result.Success)
                return result;
        }

        // If message did not contain command, send it to listeners
        foreach (var listener in listeners)
        {
            var result = await listener.HandleMessageAsync(message, userContext, user.UserId);
            if (result.Success)
                return result;
        }

        return false;
    }

    private async Task HandleCallbackQueryAsync(CallbackQuery callbackQuery, ITelegramBotClient client, UserContext userContext)
    {
        var sender = callbackQuery.From!;

        var isNewUser = userContext.Users.All(u => u.TelegramId != sender.Id);
        var user = userContext.GetOrAddUser(sender.Id, sender.FirstName, sender.Username);
        TouchActivity(user);

        logger.Information("Received callback query [{callbackQueryId}] with data '{data}' on message [{messageId}] from user [{userId}] '{firstname}'{newUser}", callbackQuery.Id, callbackQuery.Data, callbackQuery.Message?.MessageId, user.UserId, user.FirstName, isNewUser ? " (new user)" : string.Empty);

        if (callbackQuery.Message is null || callbackQuery.Message.MessageId < user.LastBotMessageId)
        {
            await messageSender.ClearKeyboard(user.TelegramId, callbackQuery.Message.MessageId);
            await client.AnswerCallbackQuery(callbackQuery.Id, "Управление из старых сообщений не\u00a0поддерживается.\nИспользуйте последнее сообщение или\u00a0отправьте\u00a0/start", showAlert: true);
            logger.Warning("Attempt to use old message [{oldMessageId}] (last is [{lastMessageId}]. Cleared the keyboard and showed alert to user [{userId}]", callbackQuery.Message.MessageId, user.LastBotMessageId, user.UserId);
            return;
        }

        if (callbackQuery.Data is null)
        {
            logger.Warning("Callback query [{callbackQueryId}] does not contain data", callbackQuery.Id);
            return;
        }

        // Данные tg-кнопок в тексте приходят HTML-экранированными ('&' → '&amp;'),
        // поэтому и сверка с разрешёнными запросами, и разбор параметров — по
        // расэкранированному виду
        var callbackData = QueryUtils.NormalizeCallbackData(callbackQuery.Data);

        if (callbackData != callbackQuery.Data)
            logger.Debug("Normalized callback data '{raw}' to '{normalized}'", callbackQuery.Data, callbackData);

        if (!string.IsNullOrEmpty(user.AllowedQueries))
        {
            var allowedQueries = user.AllowedQueries.Split(';');
            if (!allowedQueries.Contains(callbackData))
            {
                logger.Warning("Unexpected query [{queryId}] '{query}', allowed queries: '{allowed}'", callbackQuery.Id, callbackData, user.AllowedQueries);
                await client.AnswerCallbackQuery(callbackQuery.Id, "Произошла ошибка.\nИспользуйте\u00a0команду\u00a0/start и напишите разработчику\n(контакт в профиле бота)", showAlert: true);
                return;
            }
        }

        user.LastQueryId = callbackQuery.Id;
        await HandleUserActionAsync(userContext, user, callbackData, callbackData);
        KeyboardCleaner.Instance.CleanAll(logger, messageSender, userContext, user);
    }

    private async Task<HandleResult> HandleBotCommandAsync(UserContext userContext, UserModel userModel, MessageEntity botCommand, string messageText)
    {
        var commandText = messageText.Substring(botCommand.Offset, botCommand.Length);
        return await HandleUserActionAsync(userContext, userModel, commandText, messageText);
    }

    private async Task<HandleResult> HandleUserActionAsync(UserContext userContext, UserModel userModel, string actionText, string fullText)
    {
        var action = actions.FirstOrDefault(c => c.IsMatch(actionText));
        if (action is null)
        {
            logger.Warning("Action '{actionText}' does not match any of actions: [ {actions} ]", actionText, string.Join(", ", actions.Select(c => c.Name)));
            return false;
        }

        await action.ExecuteAsync(userContext, userModel, fullText);
        return new HandleResult { Success = true, Cleanup = action.ShouldCleanup(fullText) };
    }

    /// <summary>
    /// Любой ввод пользователя отодвигает уведомления: пока он работает в боте, они копятся
    /// в очереди (см. <see cref="Notification.NotificationDispatchService"/>).
    /// </summary>
    private static void TouchActivity(UserModel user) => user.LastActivityAt = DateTime.UtcNow;

    private static Task OnError(ITelegramBotClient client, Exception exception, CancellationToken ct) => Task.CompletedTask;
}
