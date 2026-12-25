using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using WishlistBot.Model.User;

namespace WishlistBot.Profiles;

/// <summary>Итог одного прохода <see cref="ProfileSyncService"/> — для лога и для проверок.</summary>
public class ProfileSyncReport
{
    /// <summary>Сколько человек спросили у Telegram.</summary>
    public int Asked { get; set; }

    /// <summary>Сколько раз поменялось имя.</summary>
    public int Renamed { get; set; }

    /// <summary>Сколько раз поменялся тэг (в том числе «тэг убрали»).</summary>
    public int Retagged { get; set; }

    /// <summary>Профиль не удалось прочитать или записать.</summary>
    public int Failed { get; set; }

    /// <summary>Проход прерван: Telegram подряд отвечал ошибкой — долбить дальше бессмысленно.</summary>
    public bool Aborted { get; set; }
}
