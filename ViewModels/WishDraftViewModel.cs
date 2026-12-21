using WishlistBot.Model;

namespace WishlistBot.ViewModels;

/// <summary>
/// Данные окна черновика виша (<see cref="WishlistBot.BotMessages.EditWish.WishDraftMessage"/>).
/// Собираются в базе из черновика пользователя (или из виша, который правим), а текст и кнопки
/// рисуются уже только по ним — <c>Render</c> в базу не ходит и ничего не меняет.
/// </summary>
public record WishDraftViewModel(
    /// <summary>Правим существующий виш, а не добавляем новый: от этого зависит заголовок окна.</summary>
    bool IsEditing,

    /// <summary>
    /// Какой виш правим. Нужен только нижним кнопкам («Удалить», «Готово», «Отмена»):
    /// у нового виша его нет и в кнопки он не попадает.
    /// </summary>
    long WishId,

    string Name,

    /// <summary>Описание; <see langword="null"/> — поля ещё нет («Не указано»).</summary>
    string Description,

    /// <summary>Ссылки виша в том порядке, в каком их видит владелец.</summary>
    IReadOnlyList<string> Links,

    /// <summary>Ключ картинки в медиа-базе; <see langword="null"/> — фото нет.</summary>
    string MediaKey,

    Price PriceRange,

    /// <summary>Тип виша: постоянный не бронируется, его можно дарить нескольким друзьям.</summary>
    bool IsPermanent,

    /// <summary>Пришло нажатие «Что это?»: экран должен ответить алертом про постоянный виш.</summary>
    bool ShowHelp) : ViewModel;
