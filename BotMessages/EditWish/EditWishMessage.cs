using Serilog;
using WishlistBot.QueryParameters;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

/// <summary>
/// Правка существующего виша: параметр <see cref="QueryParameterType.WishId"/> говорит,
/// какой именно. Без параметра окно ведёт себя как добавление — так в него возвращаются
/// кнопки «Отмена»/«Очистить» из подэкранов нового виша.
/// </summary>
[AllowedTypes(QueryParameterType.WishId, QueryParameterType.ClearWishProperty, QueryParameterType.SetPriceTo, QueryParameterType.ToggleWishPermanence, QueryParameterType.ShowHelp)]
[ChildMessage(typeof(CompactListMessage))]
[MessageFor(typeof(EditWishQuery))]
public class EditWishMessage(ILogger logger) : WishDraftMessage(logger)
{
    protected override bool CanEdit => true;
}
