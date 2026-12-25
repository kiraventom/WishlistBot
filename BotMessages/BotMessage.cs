using Serilog;
using Telegram.Bot.Types;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Keyboard;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Notification;

namespace WishlistBot.BotMessages;

[AllowedTypes(QueryParameterType.ForceNewMessage)]
public abstract class BotMessage(ILogger logger)
{
    private bool _isInited;
    private string _queryParams;

    protected ILogger Logger { get; } = logger;

    // Текст пересоздаётся при повторной отрисовке экрана из view model
    // (ViewModelMessage.RenderScreen), поэтому сеттер закрыт для потомков, но есть.
    public MessageText Text { get; protected set; } = new();
    public BotKeyboard Keyboard { get; } = new();

    /// <summary>
    /// Короткий тост, который показывается вместо пустого ответа на нажатие кнопки
    /// (всплывающая плашка сверху, без кнопки и без отдельного экрана).
    /// </summary>
    public string ToastText { get; protected set; }

    /// <summary>
    /// Пояснение, которое показывается модальным алертом поверх чата (кнопка «Что это?»).
    /// В отличие от <see cref="ToastText"/> не исчезает само и требует нажатия «ОК».
    /// У Telegram на текст callback-ответа лимит 200 символов (иначе
    /// <c>Bad Request: MESSAGE_TOO_LONG</c>), поэтому длинный текст режем.
    /// </summary>
    public string AlertText
    {
        get => _alertText;
        protected set
        {
            if (value is not null && value.Length > MaxAlertLength)
            {
                Logger.Warning("Alert text is too long ({length} chars), truncating to {limit}: {text}", value.Length, MaxAlertLength, value);
                _alertText = value[..MaxAlertLength];
                return;
            }

            _alertText = value;
        }
    }

    private const int MaxAlertLength = 200;
    private string _alertText;

    /// <summary>
    /// Пояснение про постоянный виш. Держим в одном месте: текст уходит в алерт
    /// (<c>AnswerCallbackQuery</c>), а там лимит Telegram — 200 символов.
    /// Это вариант про <b>свой</b> виш (окно правки и своё окно виша): человек читает
    /// про себя, поэтому «вы рады всегда».
    /// </summary>
    protected const string PermanentWishHelp =
        "Постоянный виш — подарок, которому вы рады всегда (любимое вино, хорошая книга, сертификат). " +
        "Он не бронируется — его смогут подарить несколько друзей.";

    /// <summary>
    /// То же пояснение, но про <b>чужой</b> виш: вместо «вы рады всегда» подставляется имя
    /// владельца вишлиста — «&lt;имя&gt; всегда обрадуется». Примеры в скобках здесь
    /// намеренно нет: чужому вишу они не нужны, человек и так знает, что подарить.
    /// Имя влезает не всегда: у алерта жёсткий лимит <see cref="MaxAlertLength"/> (иначе
    /// <c>Bad Request: MESSAGE_TOO_LONG</c> и человек не увидит ничего), поэтому слишком
    /// длинное имя режем по границе символов и закрываем многоточием. Режем именно имя,
    /// а не текст: обрезанный конец фразы читался бы как баг.
    /// Пустое имя — не наш случай, но тогда отдаём вариант без имени, чтобы не рисовать
    /// «… всегда обрадуется».
    /// </summary>
    protected static string PermanentWishHelpFor(string ownerName)
    {
        const string beforeName = "Постоянный виш — подарок, которому ";
        const string afterName = " всегда обрадуется. Его можно дарить без брони.";

        if (string.IsNullOrWhiteSpace(ownerName))
            return PermanentWishHelp;

        var maxNameLength = MaxAlertLength - beforeName.Length - afterName.Length;
        var name = ownerName.Trim();

        if (name.Length > maxNameLength)
        {
            var cut = maxNameLength > 1 ? name[..(maxNameLength - 1)].TrimEnd() : string.Empty;
            name = cut.Length == 0 ? "…" : cut + "…";
        }

        return beforeName + name + afterName;
    }

    public bool ForceNewMessage { get; private set; }

    public async Task Init(UserContext userContext, UserModel user)
    {
        if (_isInited)
            return;

        // A notification has its own buttons and does not inherit the active screen parameters.
        if (this is INotificationMessage || !QueryParameterCollection.TryParse(user.QueryParams, out var parameters))
            parameters = new QueryParameterCollection();

        Prepare(userContext, user, parameters);
        await InitInternal(userContext, user.UserId, parameters);
        Complete(parameters);
    }

    internal void Prepare(UserContext userContext, UserModel user, QueryParameterCollection parameters)
    {
        var isNotification = this is INotificationMessage;

        if (!isNotification)
            user.BotState = BotState.Default;

        FilterParameters(parameters, AllowedTypes);

        if (!isNotification)
            FilterPositions(userContext, user);

        if (parameters.Pop(QueryParameterType.ForceNewMessage))
            ForceNewMessage = true;
    }

    internal void Complete(QueryParameterCollection parameters)
    {
        // Кнопки в тексте сериализуются при рендере. Такие экраны делают
        // снимок после разбора параметров, перед сборкой текста.
        Keyboard.InitCommonParameters(parameters);
        _queryParams = parameters.ToString();
        _isInited = true;
    }

    internal void ApplyDelivery(UserModel user, Message sent)
    {
        ApplyDeliveredState(user);

        if (this is not INotificationMessage && sent is not null)
        {
            user.LastBotMessageId = sent.MessageId;
            user.NotifiedSinceLastMessage = false;
        }
    }

    public void ApplyDeliveredState(UserModel user)
    {
        if (this is INotificationMessage)
        {
            // Кнопки уведомления (например, «В главное меню») должны работать, но не должны
            // вытеснять кнопки текущего экрана.
            var notificationQueries = Keyboard.EnumerateQueries().ToList();
            if (notificationQueries.Count != 0)
            {
                var allowed = string.IsNullOrEmpty(user.AllowedQueries)
                    ? notificationQueries
                    : user.AllowedQueries.Split(';').Concat(notificationQueries).Distinct().ToList();

                user.AllowedQueries = string.Join(';', allowed);
            }

            return;
        }

        user.QueryParams = _queryParams;
        user.AllowedQueries = string.Join(';', Keyboard.EnumerateQueries());
    }
    
    protected void DeleteWish(UserContext userContext, UserModel user, WishModel wishToDelete)
    {
        // Уведомления про этот виш больше не актуальны: выбрасываем и записи-источники,
        // и всё, что по ним уже лежит в очереди на отправку
        var notifications = userContext.Notifications
            .Where(n => n.SubjectId == wishToDelete.WishId)
            .ToList();

        foreach (var notification in notifications)
        {
            var pending = userContext.PendingNotifications
                .Where(p => p.NotificationId == notification.NotificationId)
                .ToList();

            userContext.PendingNotifications.RemoveRange(pending);
            userContext.Notifications.Remove(notification);
        }

        user.Wishes.Remove(wishToDelete);
    }

    protected abstract Task InitInternal(UserContext userContext, int userId, QueryParameterCollection parameters);

    private static void FilterParameters(QueryParameterCollection parameters, IReadOnlyCollection<QueryParameterType> allowedTypes)
    {
        var disallowedTypes = parameters.Select(p => p.Type).Except(allowedTypes);

        foreach (var disallowedType in disallowedTypes)
            parameters.Pop(disallowedType);
    }

    private void FilterPositions(UserContext userContext, UserModel user)
    {
        // Строки-спутники грузит тот, кто достал пользователя: GetOrAddUser в контроллере,
        // SendOrEditBotMessage — для экранов. Если какой-то вызов забыл Include, дочитываем
        // здесь (без второго запроса, когда всё уже загружено), чтобы страницы списков
        // не перестали сбрасываться молча.
        var listPositionsReference = userContext.Entry(user).Reference(u => u.ListPositions);
        if (!listPositionsReference.IsLoaded)
            listPositionsReference.Load();

        if (user.ListPositions is null)
        {
            Logger.Warning("User [{userId}] list positions is null", user.UserId);
            return;
        }

        var listPositions = user.ListPositions;

        EnsureListPosition(userContext, listPositions, ListPosition.Friend);
        EnsureListPosition(userContext, listPositions, ListPosition.Claim);
        EnsureListPosition(userContext, listPositions, ListPosition.AdminBroadcast);
        EnsureListPosition(userContext, listPositions, ListPosition.AdminUserPage);

        foreach (var listPosition in Enum.GetValues<ListPosition>().Except(AllowedPositions))
            listPositions.GetListPosition(listPosition).Page = 0;
    }

    private static void EnsureListPosition(UserContext userContext, ListPositionsModel listPositions, ListPosition position)
    {
        switch (position)
        {
            case ListPosition.Friend: EnsureReference(userContext, listPositions, l => l.FriendPage); break;
            case ListPosition.Claim: EnsureReference(userContext, listPositions, l => l.ClaimPage); break;
            case ListPosition.AdminBroadcast: EnsureReference(userContext, listPositions, l => l.AdminBroadcastPage); break;
            case ListPosition.AdminUserPage: EnsureReference(userContext, listPositions, l => l.AdminUserPage); break;
            default: throw new NotSupportedException();
        }
    }

    // Rows created before the AdjustListPosition migration have NULL foreign keys, so the navigation
    // is an untracked instance left by the property initializer: all writes to it are silently lost.
    // Attach a real row instead, so that the page finally starts to persist for those users.
    private static void EnsureReference(
        UserContext userContext,
        ListPositionsModel listPositions,
        Expression<Func<ListPositionsModel, ListPositionModel>> navigation)
    {
        var reference = userContext.Entry(listPositions).Reference(navigation);
        reference.Load();

        if (reference.CurrentValue is null || userContext.Entry(reference.CurrentValue).State == EntityState.Detached)
            reference.CurrentValue = new ListPositionModel();
    }

    private IReadOnlyCollection<QueryParameterType> AllowedTypes => MessageMetadata.GetAllowedTypes(GetType());
    private IReadOnlyCollection<ListPosition> AllowedPositions => MessageMetadata.GetAllowedListPositions(GetType());
}
