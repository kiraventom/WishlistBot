using Microsoft.EntityFrameworkCore;
using Serilog;
using WishlistBot.BotMessages;
using WishlistBot.Media;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

public sealed class ShowWishCommand(ILogger logger)
{
    public async Task<ShowWishViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var users = userContext.Users.Include(u => u.Wishes);
        var (sender, target) = UserBotMessage.GetSenderAndTarget(users, userId, parameters);

        parameters.Pop(QueryParameterType.WishId, out var wishId);

        var wish = target.Wishes.FirstOrDefault(w => w.WishId == wishId);

        if (parameters.Pop(QueryParameterType.SaveDraft))
        {
            userContext.Entry(sender).Reference(u => u.CurrentWish).Load();
            userContext.Entry(sender.CurrentWish).Collection(u => u.Links).Load();

            var draft = sender.CurrentWish;
            WishModel newWish;
            if (draft.Original is not null)
                newWish = await EditWish(userContext, sender, draft);
            else
                newWish = await AddWish(userContext, sender, draft);

            sender.CurrentWish = null;
            wish = newWish;
        }

        if (wish is null)
            return new WishNotFoundViewModel(target.FirstName) { CommonParameters = parameters.ToString() };

        var readOnly = sender.UserId != target.UserId;

        // Флаг «вернуться в Мои брони» приходит с вишами, открытыми из списка броней,
        // и с кнопкой «Снять бронь» (см. CollectClaim). Вынимаем его сразу: незабранный
        // параметр уезжает в данные всех кнопок экрана (BotKeyboard.InitCommonParameters),
        // поэтому кнопкам ленты броней флаг передаётся явно, а кнопки обычного окна его не видят
        var returnToMyClaims = parameters.Pop(QueryParameterType.ReturnToMyClaims);

        if (readOnly)
        {
            var claimRequested = parameters.Pop(QueryParameterType.ClaimWish);

            // Постоянный виш бронировать нельзя: кнопок нет, а пришедший запрос игнорируем
            if (!wish.IsPermanent && claimRequested)
            {
                // Claim unclaimed wish
                if (wish.ClaimerId is null)
                {
                    wish.ClaimerId = userId;

                    // If claimer is not a friend of the wish owner, make them friends automatically
                    if (!FriendshipManager.IsFriend(userContext, sender.UserId, target.UserId))
                    {
                        await FriendshipScreenCommand.AddFriend(userContext, sender, target);
                    }
                }
                // Unclaim wish claimed by sender
                else if (wish.ClaimerId == userId)
                {
                    wish.ClaimerId = null;
                }
                else
                {
                    logger.Error("ShowWish: parameters contain ClaimWish, but wish.ClaimerId is nor null neither [{senderId}], but [{claimerId}]", userId, wish.ClaimerId);
                }
            }

            if (!wish.IsPermanent && wish.ClaimerId is not null)
            {
                var claimer = userContext.Users.FirstOrDefault(u => u.UserId == wish.ClaimerId);
                if (claimer is null)
                {
                    logger.Error("Wish [{wishId}]: Claimer [{claimerId}] not found in database. Cleaning ClaimerId", wish.WishId, wish.ClaimerId);
                    wish.ClaimerId = null;
                }
            }
        }
        else
        {
            // Своё окно открыли — незаконченный черновик правки больше не нужен
            userContext.Entry(sender).Reference(u => u.CurrentWish).Load();
            if (sender.CurrentWish is not null)
            {
                userContext.WishDrafts.Remove(sender.CurrentWish);
                sender.CurrentWish = null;
            }
        }

        userContext.Entry(wish).Collection(w => w.Links).Load();

        // Параметр вынимаем всегда, даже если кнопки нет: иначе он останется в QueryParams
        // и уедет в кнопки следующего экрана
        var showHelp = parameters.Pop(QueryParameterType.ShowHelp);

        // Строка о брони — только в чужом окне и не у постоянного виша
        var claim = readOnly && !wish.IsPermanent
            ? CollectClaim(userContext, wish, userId)
            : null;

        var navigation = CollectNeighbours(userContext, sender, target, wish, returnToMyClaims);

        return new WishScreenViewModel(
            WishId: wish.WishId,
            Name: wish.Name,
            Description: wish.Description,
            MediaKey: wish.MediaKey,
            PriceRange: wish.PriceRange,
            Links: wish.Links.Select(link => link.Url).ToList().AsReadOnly(),
            IsPermanent: wish.IsPermanent,
            OwnedByViewer: !readOnly,
            Claim: claim,
            Previous: navigation.Previous,
            Next: navigation.Next,
            BackList: navigation.BackList,
            BackPageIndex: navigation.BackPageIndex,
            ShareLink: wish.BuildLink(target.SubscribeId),
            OwnerFirstName: target.FirstName,
            ShowHelp: showHelp) { CommonParameters = parameters.ToString() };
    }

    /// <summary>Кто забронировал виш: на этот ответ опирается строка о брони.</summary>
    private static WishClaimViewModel CollectClaim(UserContext userContext, WishModel wish, int userId)
    {
        if (wish.ClaimerId is null)
            return new WishClaimViewModel(WishClaimState.Unclaimed);

        if (wish.ClaimerId == userId)
            return new WishClaimViewModel(WishClaimState.ClaimedByViewer);

        userContext.Entry(wish).Reference(w => w.Claimer).Load();

        return new WishClaimViewModel(
            WishClaimState.ClaimedByOther,
            new WishUserRef(wish.Claimer.FirstName, wish.Claimer.TelegramId, wish.Claimer.Tag));
    }

    /// <summary>
    /// Стрелки «предыдущий/следующий» и кнопка «Назад»: из какого списка человек листает,
    /// такой список и продолжается. Окно, открытое из «Моих броней», листается лентой броней
    /// зрителя, обычное — вишлистом владельца (в порядке зрителя).
    /// </summary>
    private static WishNavigation CollectNeighbours(
        UserContext userContext,
        UserModel sender,
        UserModel target,
        WishModel wish,
        bool returnToMyClaims)
    {
        return returnToMyClaims
            ? CollectClaimNeighbours(userContext, sender, wish)
            : CollectWishlistNeighbours(userContext, sender, target, wish);
    }

    /// <summary>
    /// Лента «Моих броней» — по броням самого зрителя (он и есть бронирующий: окно
    /// открыто из его списка броней). Именно поэтому берётся sender, а не wish.Claimer:
    /// после «Снять бронь» Claimer-а уже нет, а листать брони человек продолжает —
    /// снимает несколько броней подряд, не возвращаясь в список. Раньше здесь падало
    /// на пустом wish.Claimer (исключение ловил BotMessageSender и показывал «Что-то
    /// пошло не так», а снятая бронь в это время уже сохранялась — см. коммит апдейта)
    /// </summary>
    private static WishNavigation CollectClaimNeighbours(UserContext userContext, UserModel sender, WishModel wish)
    {
        // Владелец виша и его профиль нужны для того же порядка, что в списке броней
        // (сортировка по ближайшему ДР) — иначе стрелки ходили бы не по тому списку
        userContext.Entry(sender).Collection(u => u.ClaimedWishes)
            .Query().Include(cw => cw.Owner).ThenInclude(owner => owner.Profile).Load();
        userContext.Entry(wish).Reference(w => w.Owner).Query().Include(owner => owner.Profile).Load();

        var claimedWishes = sender.GetSortedClaimedWishes();

        var totalCount = claimedWishes.Count;
        var index = claimedWishes.IndexOf(wish);

        // Бронь могли снять прямо на этом экране: виша в списке уже нет, но место,
        // которое он занимал, известно — по нему и считаем соседей
        var listed = index >= 0;
        if (!listed)
            index = sender.GetClaimSlot(wish);

        var prevIndex = index - 1;
        var nextIndex = listed ? index + 1 : index;

        var previous = index > 0
            ? new WishNeighbour(claimedWishes[prevIndex].WishId, prevIndex + 1)
            : null;

        var next = nextIndex < totalCount
            ? new WishNeighbour(claimedWishes[nextIndex].WishId, nextIndex + 1)
            : null;

        // Return to the page of the claims list that contains this wish
        var backPageIndex = TextListMessageUtils.GetPageIndex(Math.Min(index, Math.Max(totalCount - 1, 0)), CompactListMessage.WishesPerPage);

        return new WishNavigation(previous, next, WishBackList.MyClaims, backPageIndex);
    }

    /// <summary>Обычное окно: листается вишлистом владельца в том порядке, в каком его видит зритель.</summary>
    private static WishNavigation CollectWishlistNeighbours(UserContext userContext, UserModel sender, UserModel target, WishModel wish)
    {
        userContext.Entry(sender).Collection(u => u.WishViewSettings).Load();
        userContext.Entry(wish).Reference(w => w.Owner).Load();
        userContext.Entry(wish.Owner).Collection(c => c.Wishes).Load();

        var wishViewSettings = sender.GetOrCreateViewerTarget<WishViewSettingsModel>(target.UserId);
        var location = wish.Owner.LocateWish(wishViewSettings, wish);
        var wishes = location.Wishes;
        var index = location.Index;

        var totalCount = wishes.Count;

        var previousWish = index > 0
            ? new WishNeighbour(wishes[index - 1].WishId, index)
            : null;

        var nextWish = index < totalCount - 1
            ? new WishNeighbour(wishes[index + 1].WishId, index + 2)
            : null;

        // Return to the page of the wishlist that contains this wish
        var pageIndex = TextListMessageUtils.GetPageIndex(index, CompactListMessage.WishesPerPage);

        return new WishNavigation(previousWish, nextWish, WishBackList.Wishlist, pageIndex);
    }

    private async Task<WishModel> AddWish(UserContext userContext, UserModel user, WishDraftModel draft)
    {
        if (draft is null)
        {
            logger.Error("[{uId}]: New wish is null", user.UserId);
            throw new NotSupportedException("Current wish is null");
        }

        var newWish = WishModel.FromDraft(draft);

        user.Wishes.Add(newWish);
        userContext.SaveChanges();

        var newWishNotification = new NotificationModel()
        {
            SourceId = user.UserId,
            SubjectId = newWish.WishId,
            Type = NotificationMessageType.NewWish
        };

        await NotificationService.Instance.SendToFriends(newWishNotification, userContext);

        return newWish;
    }

    /// <summary>
    /// Применяет черновик к существующему вишу <b>на месте</b>.
    ///
    /// Виш — это его <see cref="WishModel.WishId"/>: по нему ходят все кнопки и ссылки,
    /// которые бот уже выдал (кнопка «Перейти к вишу» в уведомлении, диплинк
    /// <c>a=sw_…</c>, ссылка «Поделиться»). Раньше правка удаляла строку и создавала новую,
    /// и виш получал новый идентификатор — после любого «Готово» (даже без единого
    /// изменения) все ранее отправленные кнопки начинали говорить «Виш не найден!
    /// Вероятно, он был удалён», хотя виш никуда не делся. Поэтому обновляем поля
    /// у той же строки, а бронь и порядок в списке не трогаем вообще.
    /// </summary>
    private async Task<WishModel> EditWish(UserContext userContext, UserModel user, WishDraftModel draft)
    {
        userContext.Entry(draft).Reference(d => d.Original).Load();

        // Черновик без связи с вишем — это не правка, а новый виш (так ведёт себя
        // легаси-черновик, у которого OriginalId пуст)
        if (draft.Original is null)
        {
            logger.Error("Draft {draftId} is not connected to original, adding it as a new wish", draft.WishDraftId);

            var recoveredWish = WishModel.FromDraft(draft);

            user.Wishes.Add(recoveredWish);
            userContext.SaveChanges();
            return recoveredWish;
        }

        var editedWish = draft.Original;

        userContext.Entry(editedWish).Collection(w => w.Links).Load();

        var wishPropertyType = WishPropertyType.None;

        if (editedWish.Name != draft.Name)
            wishPropertyType |= WishPropertyType.Name;

        if (editedWish.Description != draft.Description)
            wishPropertyType |= WishPropertyType.Description;

        if (!editedWish.Links.SequenceEqual(draft.Links))
            wishPropertyType |= WishPropertyType.Links;

        if (editedWish.MediaKey != draft.MediaKey)
            wishPropertyType |= WishPropertyType.Media;

        // О смене типа виша сообщаем отдельно: только когда виш стал постоянным
        var becamePermanent = draft.IsPermanent && !editedWish.IsPermanent;

        ApplyDraft(userContext, editedWish, draft);

        userContext.SaveChanges();

        if (wishPropertyType != WishPropertyType.None)
        {
            var editWishNotification = new NotificationModel()
            {
                SourceId = user.UserId,
                SubjectId = editedWish.WishId,
                Type = NotificationMessageType.WishEdit,
            };

            editWishNotification.SetExtraInt((int)wishPropertyType);

            // Об изменении виша знает только тот, кто его забронировал
            await NotificationService.Instance.SendToClaimer(editWishNotification, userContext, editedWish.ClaimNotificationRecipientId);
        }

        if (becamePermanent)
        {
            var permanentNotification = new NotificationModel()
            {
                SourceId = user.UserId,
                SubjectId = editedWish.WishId,
                Type = NotificationMessageType.WishPermanent,
            };

            await NotificationService.Instance.SendToFriends(permanentNotification, userContext);
        }

        return editedWish;
    }

    /// <summary>
    /// Переносит поля черновика в виш. Бронь (<see cref="WishModel.ClaimerId"/>) и порядок
    /// в списке (<see cref="WishModel.Order"/>) не трогаем: правка не должна ни снимать бронь,
    /// ни переставлять виш в чужом вишлисте.
    /// </summary>
    private static void ApplyDraft(UserContext userContext, WishModel wish, WishDraftModel draft)
    {
        // Картинка могла смениться. Старый блоб и его стикер-миниатюру освобождаем так же,
        // как при удалении виша: после коммита MediaStorage удалит то, на что никто
        // больше не ссылается (см. UserContext.SaveChanges)
        if (!string.Equals(wish.MediaKey, draft.MediaKey, StringComparison.Ordinal))
            MediaStorage.ReleaseLater([wish.MediaKey]);

        wish.Name = draft.Name;
        wish.Description = draft.Description;
        wish.MediaKey = draft.MediaKey;
        wish.PriceRange = draft.PriceRange;
        wish.IsPermanent = draft.IsPermanent;

        RewriteLinks(userContext, wish, draft);
    }

    /// <summary>
    /// Ссылки виша приводим к набору из черновика. Сравнение — по Url
    /// (<see cref="LinkModel.Equals"/>), у самих строк другой идентификатор.
    /// </summary>
    private static void RewriteLinks(UserContext userContext, WishModel wish, WishDraftModel draft)
    {
        if (wish.Links.SequenceEqual(draft.Links))
            return;

        foreach (var link in wish.Links.ToList())
        {
            wish.Links.Remove(link);
            userContext.Links.Remove(link);
        }

        foreach (var draftLink in draft.Links)
            wish.Links.Add(new LinkModel { Url = draftLink.Url });
    }
}
