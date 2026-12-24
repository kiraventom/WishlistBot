using WishlistBot.Model;
using WishlistBot.Model.User;

namespace WishlistBot.ViewModels;

internal sealed record AdminUserNeighbour(int UserId, int Number);

internal sealed record UserAdminViewModel(int UserId, long TelegramId, string FirstName,
    string SubscribeId, string Tag, bool IsAdmin, BotState BotState, string LastQueryId,
    int? LastBotMessageId, string CurrentWishName, int WishesCount, int VisibleClaimsCount,
    int FriendsCount, int ClaimedWishesCount, bool SendNotifications, bool ReceiveWishNotifications,
    bool NewFriendNotifications, Birthday? Birthday, string Notes, string QueryParams, string AllowedQueries,
    AdminUserNeighbour Previous, AdminUserNeighbour Next) : ViewModel;
