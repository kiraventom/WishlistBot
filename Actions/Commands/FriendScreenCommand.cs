using Microsoft.EntityFrameworkCore;
using WishlistBot.Media;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class FriendScreenCommand
{
    internal static FriendViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var sender = userContext.Users
            .Include(u => u.Friends)
            .Include(u => u.Profile)
            .First(u => u.UserId == userId);

        // Профиль — не список: страница, пришедшая из списка друзей, дальше не идёт,
        // иначе она подменит запомненную страницу вишлиста
        parameters.Pop(QueryParameterType.SetListPageTo);

        parameters.Peek(QueryParameterType.UserId, out var targetId);

        var target = userContext.Users
            .Include(u => u.Wishes)
            .Include(u => u.Profile)
            .Include(u => u.Avatar)
            .FirstOrDefault(u => u.UserId == targetId);

        if (target is null)
            return new FriendViewModel(null) { CommonParameters = parameters.ToString() };

        var avatarKey = AvatarPackService.BuildMediaKey(target.TelegramId);
        var mediaKey = target.Avatar?.CustomEmojiId is not null && MediaStorage.Instance.HasData(avatarKey)
            ? avatarKey
            : null;

        FriendBirthdayView birthdayView = null;
        if (target.Profile.Birthday is { } birthday)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var nextBirthday = BirthdayUtils.GetNextBirthday(birthday, today);
            birthdayView = new(birthday.BirthDate, nextBirthday, BirthdayUtils.GetDaysUntil(nextBirthday, today),
                BirthdayUtils.GetAge(birthday, nextBirthday));
        }

        return new(new FriendProfileView(target.FirstName, target.TelegramId, target.Tag,
            sender.UserId == target.UserId, sender.IsFriendOf(target.UserId), target.Wishes.Count,
            mediaKey, birthdayView, target.Profile.Notes, target.GetSubscribeLink()))
        {
            CommonParameters = parameters.ToString()
        };
    }
}
