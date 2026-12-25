using Serilog;
using WishlistBot.Queries;
using WishlistBot.BotMessages;
using WishlistBot.Queries.Admin;
using WishlistBot.Model.User;

namespace WishlistBot.Actions;

public class QueryAction<T>(ILogger logger, BotMessageSender sender, MessageFactory messageFactory, ShowWishFlow wishFlow)
   : UserAction(logger, sender) where T : IQuery, new()
{
   public QueryAction(ILogger logger, BotMessageSender sender, MessageFactory messageFactory)
      : this(logger, sender, messageFactory, new ShowWishFlow(logger, sender, new Commands.ShowWishCommand(logger))) { }

   private readonly IQuery _query = new T();

   private MessageFactory MessageFactory { get; } = messageFactory;

   public override string Name => _query.Data;

   public sealed override async Task ExecuteAsync(UserContext userContext, UserModel user, string actionText)
   {
      if (_query is IAdminQuery && !user.IsAdmin)
      {
         Logger.Warning("{query} sent, but [{id}] is not admin", Name, user.UserId);
         return;
      }

      QueryUtils.TryParseQueryStr(actionText, out _, out var parameters);

      var queryId = user.LastQueryId;
      user.LastQueryId = null;

      BotMessage message;
      if (_query is ShowWishQuery)
      {
         message = await wishFlow.Execute(userContext, user, parameters);
      }
      else
      {
         // Listeners need the parameters when a later message completes the action.
         user.QueryParams = parameters.ToString();

         message = MessageFactory.Build(_query, userContext, queryId);
         await Sender.SendOrEdit(userContext, user.UserId, message);
      }

      // Отвечаем после сборки сообщения: экран может попросить короткий тост вместо пустого
      // ответа или модальный алерт с пояснением («Что это?»)
      if (message?.AlertText is { } alertText)
         await Sender.AnswerCallbackQuery(queryId, alertText, showAlert: true);
      else
         await Sender.AnswerCallbackQuery(queryId, message?.ToastText);
   }

   public override bool IsMatch(string actionText)
   {
      var didParse = QueryUtils.TryParseQueryStr(actionText, out var name, out _);
      return didParse && base.IsMatch(name);
   }
}
