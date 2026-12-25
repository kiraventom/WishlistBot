using Serilog;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages;

/// <summary>
/// Экран, разделённый на два шага (этап 2 рефакторинга «экран сначала, коммит потом»,
/// образец — SwineBot):
/// <list type="number">
/// <item><see cref="Collect"/> — читает и меняет сущности (бронь, дружба, черновик,
/// страницы списков) и возвращает плоскую view model;</item>
/// <item><see cref="Render"/> — рисует текст и кнопки только из view model: в базу не ходит
/// и ничего не меняет, поэтому его можно позвать повторно и получить тот же экран.</item>
/// </list>
/// Так исключение в отрисовке уже не может уехать пользователю вместе с наполовину
/// применёнными правками: экран собирается до отправки, а транзакцию апдейта закрывает
/// <see cref="TelegramController"/> (см. PLAN-render-first.md).
/// </summary>
public abstract class ViewModelMessage<TViewModel>(ILogger logger) : UserBotMessage(logger)
    where TViewModel : ViewModel
{
    /// <summary>
    /// Данные последнего собранного экрана. <see langword="null"/>, пока экран не собран:
    /// до <see cref="BotMessage.Init"/> и после экрана, который не смог собраться.
    /// </summary>
    public TViewModel View { get; private set; }

    protected sealed override async Task InitInternal(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        RenderScreen(await Collect(userContext, userId, parameters), parameters);
    }

    internal void RenderScreen(TViewModel viewModel, QueryParameterCollection parameters)
    {
        View = viewModel;
        Keyboard.InitCommonParameters(parameters);
        RenderScreen(viewModel);
    }

    /// <summary>
    /// Сбор данных экрана: здесь и только здесь читаются и меняются сущности.
    /// Параметры экрана разбираются тоже тут — отрисовка их уже не видит.
    /// </summary>
    protected abstract Task<TViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters);

    /// <summary>
    /// Рисует экран из view model. Текст, кнопки, алерт и тост сбрасываются, поэтому повторный
    /// вызов с той же view model даёт ровно тот же экран (это проверяет харнес — база
    /// для отрисовки не нужна вовсе).
    /// </summary>
    public void RenderScreen(TViewModel viewModel)
    {
        Text = new MessageText();
        Keyboard.ResetButtons();
        AlertText = null;
        ToastText = null;

        Render(viewModel);
    }

    /// <summary>Отрисовка: только текст и кнопки из view model, без обращений к базе.</summary>
    protected abstract void Render(TViewModel viewModel);
}
