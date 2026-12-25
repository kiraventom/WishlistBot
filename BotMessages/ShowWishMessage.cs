using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Queries.EditWish;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages;

[AllowedTypes(QueryParameterType.WishId, QueryParameterType.ClaimWish, QueryParameterType.ReturnToMyClaims, QueryParameterType.SaveDraft, QueryParameterType.ShowHelp)]
[ChildMessage(typeof(CompactListMessage))]
[MessageFor(typeof(ShowWishQuery))]
public class ShowWishMessage(ILogger logger) : ViewModelMessage<ShowWishViewModel>(logger)
{
    // Совместимость с прямым Init экрана в харнесах. Оба входа бота используют ShowWishFlow.
    protected override Task<ShowWishViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        new ShowWishCommand(Logger).Execute(userContext, userId, parameters);

    /// <summary>Отрисовка: только текст и кнопки, база не нужна.</summary>
    protected override void Render(ShowWishViewModel viewModel)
    {
        switch (viewModel)
        {
            case WishNotFoundViewModel notFound:
                RenderNotFound(notFound);
                return;

            case WishScreenViewModel screen:
                RenderWish(screen);
                return;

            default:
                throw new NotSupportedException($"ShowWish: no renderer for [{viewModel?.GetType().Name}]");
        }
    }

    private void RenderNotFound(WishNotFoundViewModel notFound)
    {
        Text.Italic("Виш не найден! Вероятно, он был удалён");
        Keyboard
            .AddButton<CompactListQuery>($"К другим вишам {notFound.OwnerFirstName}")
            .NewRow()
            .AddButton<MainMenuQuery>("В главное меню");
    }

    private void RenderWish(WishScreenViewModel screen)
    {
        const string pencilEmoji = "\u270f\ufe0f";

        // Свой виш правится этим же окном — кнопка над «Поделиться»
        if (screen.OwnedByViewer)
        {
            Keyboard
                .AddButton<EditWishQuery>($"{pencilEmoji} Редактировать", new QueryParameter(QueryParameterType.WishId, screen.WishId))
                .NewRow();
        }

        // Название — заголовком экрана, а не полем «Название: …»
        Text.Heading(screen.Name);

        // Картинка — медиа-блоком в теле сообщения: раньше экран с фото уходил отдельным
        // photo-сообщением, и весь текст был его подписью (лимит 1024 символа)
        Text.Media(screen.MediaKey);

        if (screen.Description is not null)
            Text.Quote(screen.Description);

        if (screen.Links.Count == 1)
        {
            Text.BlockBreak().Bold("Ссылка: ").InlineUrl(screen.Links[0]);
        }
        else if (screen.Links.Count > 1)
        {
            Text.BlockBreak().Bold("Ссылки:");

            Text.Bullets(screen.Links.Count, (line, index) => line.InlineUrl(screen.Links[index]));
        }

        if (screen.PriceRange != Price.NotSet)
        {
            var priceRangeString = MessageTextUtils.PriceToString(screen.PriceRange);
            Text.BlockBreak().Bold("Цена: ").Monospace(priceRangeString);
        }

        if (screen.IsPermanent)
        {
            Text.BlockBreak().Verbatim("\u2b50 Постоянный виш");

            // «Что это?» — только в чужом окне: у своего виша пояснения нет, свои
            // постоянные виши объясняет окно редактирования (кнопка под «Цена»).
            if (!screen.OwnedByViewer)
            {
                // WishId передаём явно: его вынули из параметров в начале сбора,
                // и без него кнопка открывала «Виш не найден»
                Text.Verbatim(" ").Button("Что это?", Keyboard.AddTextButton<ShowWishQuery>(
                    parameters: [new QueryParameter(QueryParameterType.WishId, screen.WishId), QueryParameter.ShowHelp]),
                    style: "primary");

                // Про чужой виш рассказываем в третьем лице, с именем владельца вишлиста:
                // «которому <имя> всегда обрадуется»
                if (screen.ShowHelp)
                    AlertText = PermanentWishHelpFor(screen.OwnerFirstName);
            }
        }

        if (screen.Claim is not null)
            RenderClaimLine(screen);

        var shareText = screen.OwnedByViewer
            ? $@"

Я добавил {screen.Name} в свой вишлист!
Открыть в Вишлист БОТ:
{screen.ShareLink}"
            : $@"

{screen.OwnerFirstName} добавил {screen.Name} в свой вишлист!
Открыть в Вишлист БОТ:
{screen.ShareLink}";

        Keyboard.AddShareButton("Поделиться", shareText)
            .NewRow();

        RenderNeighbours(screen);
    }

    /// <summary>
    /// Строка о брони внизу экрана: кто забронировал и кнопка действия.
    /// Кнопка живёт в тексте (tg-button), а не в reply_markup.
    /// </summary>
    private void RenderClaimLine(WishScreenViewModel screen)
    {
        Text.BlockBreak();

        // Окно открыто из «Моих броней» — лента броней остаётся и после снятия, поэтому
        // флаг возврата едет с обеими кнопками: и «Забронировать», и «Снять бронь»
        var claimParameters = new List<QueryParameter>
        {
            new(QueryParameterType.WishId, screen.WishId),
            QueryParameter.ClaimWish
        };

        if (screen.BackList == WishBackList.MyClaims)
            claimParameters.Add(QueryParameter.ReturnToMyClaims);

        switch (screen.Claim.State)
        {
            case WishClaimState.Unclaimed:
                Text.Verbatim("Этот виш не забронирован ");

                var claimData = Keyboard.AddTextButton<ShowWishQuery>(parameters: [.. claimParameters]);

                Text.Button("Забронировать", claimData, style: "success");
                return;

            case WishClaimState.ClaimedByViewer:
                Text.Verbatim("Этот виш забронирован вами");
                break;

            case WishClaimState.ClaimedByOther:
                var claimer = screen.Claim.Claimer;

                Text.Verbatim("Этот виш забронирован ");

                // Так же, как MessageText.InlineMention(UserModel): с ником — ссылка на t.me,
                // без ника — tg://user?id=…
                if (string.IsNullOrEmpty(claimer.Tag))
                    Text.InlineMention(claimer.FirstName, claimer.TelegramId);
                else
                    Text.InlineMention(claimer.FirstName, claimer.Tag);

                return;

            default:
                throw new NotSupportedException($"ShowWish: unknown claim state [{screen.Claim.State}]");
        }

        // Свою бронь снимаем тем же экраном; из «Моих броней» возвращаемся в список
        var unclaimData = Keyboard.AddTextButton<ShowWishQuery>(parameters: [.. claimParameters]);

        Text.Verbatim(" ").Button("Снять бронь", unclaimData, style: "danger");
    }

    /// <summary>
    /// Стрелки по ленте и «Назад». Из «Моих броней» стрелки несут флаг возврата явно:
    /// он вынут из общих параметров экрана, а по стрелкам лента броней должна остаться.
    /// </summary>
    private void RenderNeighbours(WishScreenViewModel screen)
    {
        var returnToMyClaims = screen.BackList == WishBackList.MyClaims;

        if (screen.Previous is { } previous)
            Keyboard.AddButton<ShowWishQuery>($"\u2b05\ufe0f {previous.Number}", NeighbourParameters(previous, returnToMyClaims));

        var backPage = new QueryParameter(QueryParameterType.SetListPageTo, screen.BackPageIndex);

        if (returnToMyClaims)
            Keyboard.AddButton<MyClaimsQuery>("Назад", backPage);
        else
            Keyboard.AddButton<CompactListQuery>("Назад", backPage);

        if (screen.Next is { } next)
            Keyboard.AddButton<ShowWishQuery>($"{next.Number} \u27a1\ufe0f", NeighbourParameters(next, returnToMyClaims));
    }

    private static QueryParameter[] NeighbourParameters(WishNeighbour neighbour, bool returnToMyClaims)
    {
        var wishId = new QueryParameter(QueryParameterType.WishId, neighbour.WishId);

        return returnToMyClaims
            ? [wishId, QueryParameter.ReturnToMyClaims]
            : [wishId];
    }
}
