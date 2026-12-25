using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using WishlistBot.Model;
using WishlistBot.Model.User;

namespace WishlistBot.Profiles;

/// <summary>Итог одного прохода <see cref="BirthdaySyncService"/> — для лога и для тестов.</summary>
public class BirthdaySyncReport
{
    /// <summary>Сколько профилей без даты нашлось — столько и собирались обойти.</summary>
    public int Candidates { get; set; }

    /// <summary>Сколько реально спросили (остаток может не влезть в <see cref="BirthdaySyncService.MaxPerPass"/>).</summary>
    public int Asked { get; set; }

    /// <summary>Сколько дат записали.</summary>
    public int Filled { get; set; }

    /// <summary>В Telegram даты нет (или она там битая, или человек скрыл и день с месяцем).</summary>
    public int WithoutBirthday { get; set; }

    /// <summary>Не записали: дату уже успели указать руками или профиль исчез.</summary>
    public int Skipped { get; set; }

    /// <summary>Профиль не удалось прочитать или записать.</summary>
    public int Failed { get; set; }

    /// <summary>Проход прерван: Telegram подряд отвечал ошибкой — долбить дальше бессмысленно.</summary>
    public bool Aborted { get; set; }

    /// <summary>Проход прерван: выбрали <see cref="BirthdaySyncService.MaxPerPass"/> профилей, остальные — в следующий раз.</summary>
    public bool StoppedByLimit { get; set; }
}
