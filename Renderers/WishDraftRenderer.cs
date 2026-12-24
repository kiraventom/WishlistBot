using Serilog;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.ViewModels;

using WishlistBot.BotMessages;
using WishlistBot.Keyboard;

namespace WishlistBot.Renderers;

internal sealed class WishDraftRenderer
{
    private const string EditCaption = "Изменить";
    private const string DeleteCaption = "Удалить";

    /// <summary>
    /// Строка параметра. Если значение есть — подпись, кнопки ✏️ и 🗑 справа от двоеточия,
    /// затем значение. Если нет — «Не указано» и одна кнопка («Указать» или «Добавить»).
    /// </summary>
    private void AddField(string label, bool isSet, Action<MessageText> renderValue, string editData,
        string deleteData = null, string emptyCaption = "Указать", bool valueOnSameLine = false)
    {
        Text.BlockBreak().Bold($"{label}: ");

        if (!isSet)
        {
            Text.Verbatim($"Не указано ").Button(emptyCaption, editData);
            return;
        }

        AddEditButtons(editData, deleteData);

        if (valueOnSameLine)
            Text.Verbatim(" ");

        renderValue(Text);
    }

    private void AddEditButtons(string editData, string deleteData)
    {
        Text.Button(EditCaption, editData);

        if (deleteData is not null)
            Text.Verbatim(" ").Button(DeleteCaption, deleteData);
    }

    private string DeleteData(WishPropertyType property) =>
        Keyboard.AddTextButton<EditWishQuery>(parameters: new QueryParameter(QueryParameterType.ClearWishProperty, (int)property));

    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }
    private string AlertText { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard, string AlertText) Render(WishDraftViewModel viewModel)
    {
        var renderer = new WishDraftRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard, renderer.AlertText);
    }

    private void Build(WishDraftViewModel wishDraft)
    {
        if (wishDraft.ShowHelp)
            AlertText = BotMessage.PermanentWishHelp;

        // Кнопки полей переехали в текст (tg-button рядом с каждым параметром),
        // в клавиатуре остались только «Готово» / «Отмена» / «Удалить»
        AddControls(wishDraft);

        Text.Heading(wishDraft.IsEditing ? "Редактирование виша" : "Добавление виша");

        // Фото — медиа-блок в теле окна, а не отдельное сообщение с подписью
        Text.Media(wishDraft.MediaKey);

        // Фото идёт сразу под картинкой, до остальных полей
        AddField("Фото", wishDraft.MediaKey is not null,
            _ => { },
            Keyboard.AddTextButton<SetWishMediaQuery>(),
            DeleteData(WishPropertyType.Media),
            emptyCaption: "Добавить");

        // Название: значение, а за ним — кнопки «максимально справа»
        Text.BlockBreak().Bold("Название: ").Monospace(wishDraft.Name).Verbatim(" ");
        AddEditButtons(Keyboard.AddTextButton<SetWishNameQuery>(), null);

        // Описание и ссылки-блоки: кнопки справа от двоеточия, значение — следующей строкой
        AddField("Описание", wishDraft.Description is not null,
            text => text.Quote(wishDraft.Description),
            Keyboard.AddTextButton<SetWishDescriptionQuery>(),
            DeleteData(WishPropertyType.Description));

        if (wishDraft.Links.Count == 1)
        {
            // Одна ссылка — всё в одну строку: «Ссылка: <ссылка> ✏️ 🗑»
            Text.BlockBreak().Bold("Ссылка: ").InlineUrl(wishDraft.Links[0]);
            Text.Verbatim(" ");
            AddEditButtons(Keyboard.AddTextButton<SetWishLinksQuery>(), DeleteData(WishPropertyType.Links));
        }
        else
        {
            AddField("Ссылки", wishDraft.Links.Count != 0,
                text => text.Bullets(wishDraft.Links.Count, (line, index) => line.InlineUrl(wishDraft.Links[index])),
                Keyboard.AddTextButton<SetWishLinksQuery>(),
                wishDraft.Links.Count != 0 ? DeleteData(WishPropertyType.Links) : null,
                emptyCaption: "Добавить");
        }

        // Цена: значение, затем кнопки — как у названия
        Text.BlockBreak().Bold("Цена: ");

        if (wishDraft.PriceRange == Price.NotSet)
        {
            Text.Verbatim("Не указано ").Button("Указать", Keyboard.AddTextButton<SetWishPriceQuery>());
        }
        else
        {
            Text.Monospace(MessageTextUtils.PriceToString(wishDraft.PriceRange)).Verbatim(" ");
            AddEditButtons(Keyboard.AddTextButton<SetWishPriceQuery>(), DeleteData(WishPropertyType.Price));
        }

        Text.BlockBreak().Bold("Тип виша: ");

        if (wishDraft.IsPermanent)
        {
            Text.Verbatim("\u2b50 постоянный ").Button("Сделать обычным",
                Keyboard.AddTextButton<EditWishQuery>(parameters: QueryParameter.ToggleWishPermanence));
        }
        else
        {
            Text.Verbatim("обычный ").Button("Сделать постоянным",
                Keyboard.AddTextButton<EditWishQuery>(parameters: QueryParameter.ToggleWishPermanence));

            Text.Verbatim(" ").Button("Что это?",
                Keyboard.AddTextButton<EditWishQuery>(parameters: QueryParameter.ShowHelp), style: "primary");
        }
    }

    private void AddControls(WishDraftViewModel wishDraft)
    {
        if (wishDraft.IsEditing)
        {
            Keyboard.AddButton<ConfirmDeleteWishQuery>(new QueryParameter(QueryParameterType.WishId, wishDraft.WishId));
            Keyboard.NewRow();
            Keyboard.AddButton<ShowWishQuery>("Готово", QueryParameter.SaveDraft, new QueryParameter(QueryParameterType.WishId, wishDraft.WishId));
            Keyboard.AddButton<ShowWishQuery>("Отмена");
        }
        else
        {
            Keyboard.AddButton<ShowWishQuery>("Готово", QueryParameter.SaveDraft);
            Keyboard.AddButton<CompactListQuery>("Отмена");
        }
    }
}
