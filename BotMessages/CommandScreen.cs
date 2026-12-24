using Serilog;
using WishlistBot.Keyboard;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages;

/// <summary>Адаптер команды и рендерера, который хранит DTO для повторной отрисовки.</summary>
public abstract class CommandScreen<TViewModel>(ILogger logger) : UserBotMessage(logger)
    where TViewModel : ViewModel
{
    public TViewModel View { get; private set; }

    protected sealed override async Task BuildScreen(UserContext context, int userId, QueryParameterCollection parameters)
    {
        View = await ExecuteCommand(context, userId, parameters);
        RenderScreen(View);
    }

    protected abstract Task<TViewModel> ExecuteCommand(UserContext context, int userId, QueryParameterCollection parameters);

    public void RenderScreen(TViewModel viewModel)
    {
        var rendered = RenderView(viewModel);
        (Text, Keyboard, AlertText) = rendered;
    }

    protected abstract (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(TViewModel viewModel);
}
