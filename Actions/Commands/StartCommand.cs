using Serilog;
using WishlistBot.BotMessages;
using WishlistBot.BotMessages.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using WishlistBot.BotMessages.Admin.Users;
using WishlistBot.BotMessages.Admin.Broadcasts;
using WishlistBot.BotMessages.Settings;
using WishlistBot.BotMessages.Profile;

namespace WishlistBot.Actions.Commands;

public class StartCommand(ILogger logger, IScreenSender sender, MessageFactory messages) : Command(logger, sender)
{
    public const string CommandName = "/start";
    public override string Name => CommandName;

    public override async Task ExecuteAsync(UserContext userContext, UserModel user, string actionText, CancellationToken cancellationToken = default)
    {
        user.QueryParams = null;

        userContext.Entry(user).Reference(u => u.CurrentWish).Load();
        user.CurrentWish = null;

        if (TryParseInviteLink(actionText, out var subscribeId))
        {
            await HandleInviteLink(userContext, user, subscribeId, cancellationToken);
            return;
        }

        if (DeepLink.TryParse(actionText, out var kind, out var parameters))
        {
            var handled = kind switch
            {
                DeepLink.Kind.Wish => await HandleWishLink(userContext, user, parameters, cancellationToken),
                DeepLink.Kind.Friend => await HandleFriendLink(userContext, user, parameters, cancellationToken),
                DeepLink.Kind.Wishlist => await HandleWishlistLink(userContext, user, parameters, cancellationToken),
                DeepLink.Kind.Broadcast => await HandleBroadcastLink(userContext, user, parameters, cancellationToken),
                DeepLink.Kind.AdminUser => await HandleAdminUserLink(userContext, user, parameters, cancellationToken),
                DeepLink.Kind.Settings => await HandleSettingsLink(userContext, user, parameters, cancellationToken),
                DeepLink.Kind.Profile => await HandleProfileLink(userContext, user, cancellationToken),
                DeepLink.Kind.CleanupSnooze => await HandleCleanupSnoozeLink(userContext, user, cancellationToken),
                _ => false,
            };

            if (handled)
                return;
        }

        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<MainMenuMessage>(), forceNewMessage: true, cancellationToken: cancellationToken);
    }

    public override bool ShouldCleanup(string actionText) =>
        !TryParseInviteLink(actionText, out _) && DeepLink.TryParse(actionText, out _, out _);

    private async Task HandleInviteLink(UserContext userContext, UserModel user, string subscribeId, CancellationToken cancellationToken)
    {
        var userToAddAsFriend = userContext.Users.FirstOrDefault(u => u.SubscribeId == subscribeId);

        if (userToAddAsFriend is null)
        {
            await Sender.SendOrEdit(userContext, user.UserId, messages.Create<FailFriendLinkMessage>(), forceNewMessage: true, cancellationToken: cancellationToken);
            return;
        }

        if (userToAddAsFriend == user)
        {
            await Sender.SendOrEdit(userContext, user.UserId, messages.Create<MainMenuMessage>(), forceNewMessage: true, cancellationToken: cancellationToken);
            return;
        }

        SetQueryParams(user, new QueryParameter(QueryParameterType.UserId, userToAddAsFriend.UserId));
        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<AddFriendMessage>(), forceNewMessage: true, cancellationToken: cancellationToken);
    }

    private async Task<bool> HandleWishLink(UserContext userContext, UserModel user, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        if (!parameters.TryGetValue(DeepLink.UserKey, out var userSubscribeId)
            || !parameters.TryGetValue(DeepLink.WishIdKey, out var wishIdStr)
            || !int.TryParse(wishIdStr, out var wishId))
        {
            return false;
        }

        var wishOwner = userContext.Users.FirstOrDefault(u => u.SubscribeId.StartsWith(userSubscribeId));
        if (wishOwner is null)
            return false;

        var queryParameters = new List<QueryParameter>
        {
            new(QueryParameterType.UserId, wishOwner.UserId),
            new(QueryParameterType.WishId, wishId),
        };

        // Ссылка из списка броней должна вернуть обратно в этот список
        if (parameters.TryGetValue(DeepLink.ReturnToClaimsKey, out var claimsFlag) && claimsFlag == "1")
            queryParameters.Add(QueryParameter.ReturnToMyClaims);

        SetQueryParams(user, queryParameters.ToArray());
        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<ShowWishMessage>(), cancellationToken: cancellationToken);
        return true;
    }

    private async Task<bool> HandleFriendLink(UserContext userContext, UserModel user, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        if (!parameters.TryGetValue(DeepLink.UserKey, out var friendSubscribeId))
            return false;

        var friend = userContext.Users.FirstOrDefault(u => u.SubscribeId.StartsWith(friendSubscribeId));
        if (friend is null)
            return false;

        SetQueryParams(user, new QueryParameter(QueryParameterType.UserId, friend.UserId));
        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<FriendMessage>(), cancellationToken: cancellationToken);
        return true;
    }

    private async Task<bool> HandleWishlistLink(UserContext userContext, UserModel user, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        if (!parameters.TryGetValue(DeepLink.UserKey, out var wishlistOwnerSubscribeId))
            return false;

        var wishlistOwner = userContext.Users.FirstOrDefault(u => u.SubscribeId.StartsWith(wishlistOwnerSubscribeId));
        if (wishlistOwner is null)
            return false;

        // Страницу не передаём: вишлист открывается на той, где зритель его оставил
        SetQueryParams(user,
            new QueryParameter(QueryParameterType.UserId, wishlistOwner.UserId),
            QueryParameter.ReturnToFriends);

        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<CompactListMessage>(), cancellationToken: cancellationToken);
        return true;
    }

    private async Task<bool> HandleBroadcastLink(UserContext userContext, UserModel user, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        if (!parameters.TryGetValue(DeepLink.BroadcastIdKey, out var broadcastIdStr)
            || !int.TryParse(broadcastIdStr, out var broadcastId))
        {
            return false;
        }

        if (!user.IsAdmin)
        {
            Logger.Warning("Broadcast link called, but [{id}] is not admin", user.UserId);
            return true;
        }

        SetQueryParams(user, new QueryParameter(QueryParameterType.SetBroadcastTo, broadcastId));
        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<BroadcastMessage>(), cancellationToken: cancellationToken);
        return true;
    }

    private async Task<bool> HandleAdminUserLink(UserContext userContext, UserModel user, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        if (!parameters.TryGetValue(DeepLink.UserKey, out var userIdStr)
            || !int.TryParse(userIdStr, out var userId))
        {
            return false;
        }

        if (!user.IsAdmin)
        {
            Logger.Warning("Admin user link called, but [{id}] is not admin", user.UserId);
            return true;
        }

        SetQueryParams(user, new QueryParameter(QueryParameterType.UserId, userId));
        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<UserMessage>(), cancellationToken: cancellationToken);
        return true;
    }

    private async Task<bool> HandleSettingsLink(UserContext userContext, UserModel user, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        // Ссылка с параметром — это нажатие на тумблер: экран откроется уже с новым значением
        if (parameters.TryGetValue(DeepLink.SettingsKey, out var settingsValue)
            && long.TryParse(settingsValue, out var newSettings))
        {
            SetQueryParams(user, new QueryParameter(QueryParameterType.SetSettingsTo, newSettings));
        }

        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<SettingsMessage>(), cancellationToken: cancellationToken);
        return true;
    }

    /// <summary>
    /// «Напомнить завтра» из напоминания о чистке: откладываем и рисуем напоминание
    /// заново — там уже не будет ссылки на отсрочку, зато появится тост.
    /// </summary>
    private async Task<bool> HandleCleanupSnoozeLink(UserContext userContext, UserModel user, CancellationToken cancellationToken)
    {
        await Sender.SendOrEdit(userContext, user.UserId, messages.Cleanup(snooze: true), forceNewMessage: true, cancellationToken: cancellationToken);
        return true;
    }

    private async Task<bool> HandleProfileLink(UserContext userContext, UserModel user, CancellationToken cancellationToken)
    {
        await Sender.SendOrEdit(userContext, user.UserId, messages.Create<EditProfileMessage>(), cancellationToken: cancellationToken);
        return true;
    }

    private static void SetQueryParams(UserModel user, params QueryParameter[] parameters) =>
        user.QueryParams = new QueryParameterCollection(parameters).ToString();

    private static bool TryParseInviteLink(string actionText, out string subscribeId)
    {
        var parts = actionText.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2 && Guid.TryParse(parts[1], out _))
        {
            subscribeId = parts[1];
            return true;
        }

        subscribeId = null;
        return false;
    }
}
