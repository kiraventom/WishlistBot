namespace WishlistBot.Model.User;

public static class UserModelExtensions
{
    public static T GetOrCreateViewerTarget<T>(this UserModel userModel, int targetId) where T : IViewerTarget, new() => ViewerTargetBuilder.Instance.GetOrCreateViewerTarget<T>(userModel, targetId);

    public static IOrderedEnumerable<WishModel> GetSortedWishes(this UserModel userModel, WishViewSettingsModel viewSettings)
    {
        var descending = viewSettings?.Descending ?? false;
        var property = viewSettings?.SortProperty ?? SortProperty.Default;
        var onlyUnclaimed = viewSettings?.OnlyUnclaimed ?? false;

        return property switch
        {
            SortProperty.Default when descending && onlyUnclaimed => userModel.Wishes.Where(w => w.ClaimerId == null || w.IsPermanent).OrderByDescending(w => w.Order),
            SortProperty.Price when descending && onlyUnclaimed => userModel.Wishes.Where(w => w.ClaimerId == null || w.IsPermanent).OrderByDescending(w => ((int)w.PriceRange)),
            SortProperty.Default when descending => userModel.Wishes.OrderByDescending(w => w.Order),
            SortProperty.Price when descending => userModel.Wishes.OrderByDescending(w => ((int)w.PriceRange)),
            SortProperty.Default when onlyUnclaimed => userModel.Wishes.Where(w => w.ClaimerId == null || w.IsPermanent).OrderBy(w => w.Order),
            SortProperty.Price when onlyUnclaimed => userModel.Wishes.Where(w => w.ClaimerId == null || w.IsPermanent).OrderBy(w => ((int)w.PriceRange)),
            SortProperty.Default => userModel.Wishes.OrderBy(w => w.Order),
            SortProperty.Price => userModel.Wishes.OrderBy(w => ((int)w.PriceRange)),
            _ => userModel.Wishes.OrderByDescending(w => w.Order)
        };
    }

    /// <summary>
    /// Друзья в том же порядке, в котором их показывает экран «Мои друзья»:
    /// ближайший день рождения, затем число вишей, затем имя.
    /// </summary>
    public static List<FriendBirthday> GetSortedFriends(this UserModel userModel, DateOnly today) =>
        BirthdayUtils.SortByUpcomingBirthday(userModel.Friends.Select(f => f.Friend), today);

    /// <summary>
    /// Ищет виш в том списке, который видит зритель: с учётом сортировки и фильтра
    /// «только без брони». Если виш отфильтрован, фильтр снимается и поиск повторяется —
    /// иначе переход к вишу из уведомления вёл бы на страницу, где его не видно.
    /// </summary>
    public static WishListLocation LocateWish(this UserModel userModel, WishViewSettingsModel viewSettings, WishModel wish)
    {
        var wishes = userModel.GetSortedWishes(viewSettings).ToList();
        var index = wishes.IndexOf(wish);

        if (index == -1)
        {
            viewSettings.OnlyUnclaimed = false;
            wishes = userModel.GetSortedWishes(viewSettings).ToList();
            index = wishes.IndexOf(wish);
        }

        return new WishListLocation(wishes, index);
    }

    /// <summary>
    /// Брони в том порядке, в котором их показывает экран «Брони»: ближайший ДР владельца
    /// виша, затем его имя, затем порядок виша в вишлисте. Тот же порядок нужен экрану виша
    /// — по нему считаются стрелки «предыдущий/следующий» и страница возврата.
    /// </summary>
    public static List<WishModel> GetSortedClaimedWishes(this UserModel userModel)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        // Брони постоянных вишей в базе остаются, но в «Моих бронях» не показываются
        return userModel.ClaimedWishes
            .Where(wish => wish.HasVisibleClaim)
            .OrderClaims(today)
            .ToList();
    }

    /// <summary>
    /// Место, которое виш занимал бы в «Моих бронях», — сколько броней идёт до него.
    /// Нужно вишу, у которого бронь только что сняли на этом же экране: в списке его уже
    /// нет, а листать брони человек продолжает (снимает несколько броней подряд), поэтому
    /// стрелки и «Назад» должны вести к соседям. Порядок — тот же, что у
    /// <see cref="GetSortedClaimedWishes"/>.
    /// </summary>
    public static int GetClaimSlot(this UserModel userModel, WishModel wish)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        // Виш добавляем в конец перед сортировкой: OrderBy устойчив, так что равные ключи
        // (например, два виша одного владельца) не переставят друг друга
        var ordered = userModel.ClaimedWishes
            .Where(claimedWish => claimedWish.HasVisibleClaim)
            .Append(wish)
            .OrderClaims(today)
            .ToList();

        return ordered.IndexOf(wish);
    }

    private static IOrderedEnumerable<WishModel> OrderClaims(this IEnumerable<WishModel> wishes, DateOnly today) =>
        wishes
            .OrderBy(wish => BirthdayUtils.GetNextBirthdayOrMax(wish.Owner, today))
            .ThenBy(wish => wish.Owner.FirstName)
            .ThenBy(wish => wish.Order);

    public static string GetSubscribeLink(this UserModel userModel) => $"https://t.me/{Config.Instance.Username}?start={userModel.SubscribeId}";

    /// <summary>
    /// Ссылка на профиль пользователя внутри бота (списки друзей, броней и т.п. рендерятся ссылками).
    /// </summary>
    public static string BuildFriendLink(this UserModel userModel) =>
        DeepLink.BuildFriend(userModel.SubscribeId[..20]);

    /// <summary>Ссылка сразу на вишлист пользователя.</summary>
    public static string BuildWishlistLink(this UserModel userModel) =>
        DeepLink.BuildWishlist(userModel.SubscribeId[..20]);
}


