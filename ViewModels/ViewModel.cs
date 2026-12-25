using System.Collections.Immutable;
using WishlistBot.QueryParameters;

namespace WishlistBot.ViewModels;

/// <summary>
/// Базовый тип view model экрана — плоские данные, из которых экран рисуется без обращения
/// к базе (этап 2 рефакторинга «экран сначала, коммит потом», образец — SwineBot).
/// Сборка данных и отрисовка живут в разных методах экрана
/// (<see cref="WishlistBot.BotMessages.ViewModelMessage{TViewModel}"/>): сначала сущности
/// читаются и меняются, потом из готовой view model собираются текст и кнопки.
/// </summary>
public abstract record ViewModel
{
    // У свежего экрана ещё нет клавиатуры исходного апдейта. Сохраняем только
    // общие параметры, оставшиеся после обработки одноразовых действий в Collect.
    internal ImmutableArray<QueryParameter> CommonParameters { get; init; } = [];
}
