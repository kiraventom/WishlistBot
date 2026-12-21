using WishlistBot.Model;

namespace WishlistBot.ViewModels;

/// <summary>
/// Данные экрана виша (<see cref="WishlistBot.BotMessages.ShowWishMessage"/>).
/// Собираются в базе, а текст и кнопки рисуются уже только по ним.
/// </summary>
public abstract record ShowWishViewModel : ViewModel;

/// <summary>
/// Виш не найден: удалён или ссылка на него устарела. Нужно только имя владельца —
/// на кнопку «К другим вишам &lt;имя&gt;».
/// </summary>
public record WishNotFoundViewModel(string OwnerFirstName) : ShowWishViewModel;

/// <summary>Бронь виша с точки зрения зрителя.</summary>
public enum WishClaimState
{
    /// <summary>Никто не забронировал — в тексте кнопка «Забронировать».</summary>
    Unclaimed,

    /// <summary>Забронирован самим зрителем — в тексте кнопка «Снять бронь».</summary>
    ClaimedByViewer,

    /// <summary>Забронирован другим человеком — только упоминание, без кнопки.</summary>
    ClaimedByOther,
}

/// <summary>
/// Человек, на которого экран ссылается в тексте (сейчас — тот, кто забронировал виш).
/// Телеграм-тег нужен, чтобы выбрать вид ссылки так же, как это делает
/// <see cref="WishlistBot.Text.MessageText.InlineMention(WishlistBot.Model.User.UserModel, string)"/>:
/// с ником — <c>t.me/&lt;ник&gt;</c>, без ника — <c>tg://user?id=…</c>.
/// </summary>
public record WishUserRef(string FirstName, long TelegramId, string Tag);

/// <summary>
/// Строка о брони внизу экрана. Своих и постоянных вишей она не касается:
/// у них <see cref="WishScreenViewModel.Claim"/> — <see langword="null"/>.
/// </summary>
public record WishClaimViewModel(WishClaimState State, WishUserRef Claimer = null);

/// <summary>
/// Сосед по ленте, куда ведёт стрелка: какой виш открывается и какой у него номер в ленте
/// (номер виден на кнопке).
/// </summary>
public record WishNeighbour(int WishId, int Number);

/// <summary>Список, в который возвращает «Назад» из окна виша.</summary>
public enum WishBackList
{
    /// <summary>Вишлист владельца (обычное открытие виша).</summary>
    Wishlist,

    /// <summary>«Мои брони»: окно открыто из ленты броней зрителя.</summary>
    MyClaims,
}

/// <summary>
/// Листание окна виша: соседи по ленте и кнопка «Назад». Считаются вместе — из одного
/// и того же списка (вишлист владельца или лента «Моих броней»).
/// </summary>
public record WishNavigation(
    /// <summary>Стрелка назад; <see langword="null"/> — предыдущего виша нет.</summary>
    WishNeighbour Previous,

    /// <summary>Стрелка вперёд; <see langword="null"/> — следующего виша нет.</summary>
    WishNeighbour Next,

    WishBackList BackList,

    /// <summary>Страница списка, на которую возвращает «Назад».</summary>
    int BackPageIndex);

/// <summary>
/// Окно виша. Флаги, которые раньше читались из параметров прямо в отрисовке
/// (<see cref="ShowHelp"/>, возврат в «Мои брони»), здесь тоже данные: параметры
/// разбираются один раз при сборке, а рисование их уже не видит.
/// </summary>
public record WishScreenViewModel(
    int WishId,
    string Name,
    string Description,
    string MediaKey,
    Price PriceRange,
    IReadOnlyList<string> Links,
    bool IsPermanent,

    /// <summary>Виш принадлежит зрителю, а не открыт из чужого вишлиста.</summary>
    bool OwnedByViewer,

    /// <summary>Строка о брони; <see langword="null"/> — её на экране нет.</summary>
    WishClaimViewModel Claim,

    /// <summary>Стрелка «назад» по ленте; <see langword="null"/> — предыдущего виша нет.</summary>
    WishNeighbour Previous,

    /// <summary>Стрелка «вперёд» по ленте; <see langword="null"/> — следующего виша нет.</summary>
    WishNeighbour Next,

    WishBackList BackList,

    /// <summary>Страница списка, на которую возвращает «Назад».</summary>
    int BackPageIndex,
    /// <summary>Готовая ссылка на виш — она же в тексте «Поделиться».</summary>
    string ShareLink,

    string OwnerFirstName,

    /// <summary>Пришло нажатие «Что это?»: экран должен ответить алертом про постоянный виш.</summary>
    bool ShowHelp) : ShowWishViewModel;
