using Serilog;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Media;
using WishlistBot.Model;
using WishlistBot.Model.User;

using WishlistBot.ViewModels;

using WishlistBot.BotMessages;
using WishlistBot.Keyboard;

namespace WishlistBot.Renderers;

internal sealed class CompactListRenderer
{
    private const string ClockEmoji = "\U0001f551";
    private const string AscendingTriangle = "\U0001F53A";
    private const string DescendingTriangle = "\U0001F53B";
    private const string PlusEmoji = "\u2795";

    private MessageText Text { get; } = new();
    private BotKeyboard Keyboard { get; set; }

    internal static (MessageText Text, BotKeyboard Keyboard) Render(CompactListViewModel viewModel)
    {
        var renderer = new CompactListRenderer();
        renderer.Keyboard = BotKeyboard.FromParameters(viewModel.CommonParameters);
        renderer.Build(viewModel);
        return (renderer.Text, renderer.Keyboard);
    }

    private void Build(CompactListViewModel viewModel)
    {
        var totalCount = viewModel.TotalCount;
        var isReadOnly = viewModel.IsReadOnly;
        if (totalCount == 0)
        {
            Text.Bold("Вишлист пуст :(");
            if (isReadOnly)
            {
                if (viewModel.ReturnToFriends)
                    Keyboard.AddButton<MyFriendsQuery>("Назад");
                else
                    Keyboard.AddButton<FriendQuery>("Назад");
            }
            else
            {
                // Пустой список — это ноль вишей, но предел проверяем одинаково во всех ветках:
                // правило живёт в одном месте
                if (!WishLimits.IsFull(totalCount))
                    Keyboard.AddButton<SetWishNameQuery>($"{PlusEmoji} Добавить виш", QueryParameter.ForceNewWish);

                Keyboard.NewRow().AddButton<MainMenuQuery>("Назад");
            }

            return;
        }

        if (isReadOnly)
            Text.Heading(text => AddMention(text.Verbatim("Виши "), viewModel.Owner));
        else
            Text.Heading("Ваши виши");

        if (!isReadOnly)
        {
            Keyboard.NewRow();
            if (!WishLimits.IsFull(totalCount))
                Keyboard.AddButton<SetWishNameQuery>($"{PlusEmoji} Добавить виш", QueryParameter.ForceNewWish);
        }

        if (!isReadOnly)
            TextListMessageUtils.AddListControls<CompactListQuery, MainMenuQuery>(
                Keyboard, viewModel.Page, viewModel.FilteredCount, "Страница");
        else if (viewModel.ReturnToFriends)
            TextListMessageUtils.AddListControls<CompactListQuery, MyFriendsQuery>(
                Keyboard, viewModel.Page, viewModel.FilteredCount, "Страница");
        else
            TextListMessageUtils.AddListControls<CompactListQuery, FriendQuery>(
                Keyboard, viewModel.Page, viewModel.FilteredCount, "Страница");

        AddWishTable(viewModel);
    }

    /// <summary>
    /// Таблица вишей: название (со словом БРОНЬ и метками) и цена.
    ///
    /// Сортировка — строкой над таблицей (кнопка свойства и кнопка направления),
    /// фильтр «Все / Без брони» — кнопкой в шапке колонки «Виш». Строка сортировки
    /// скрыта, когда виш всего один, фильтр — когда в списке нет смеси забронированных
    /// и незабронированных: там кнопки ничего не меняют.
    /// </summary>
    private void AddWishTable(CompactListViewModel viewModel)
    {
        var page = viewModel.Page;
        var showPrice = viewModel.Rows.Any(wish => wish.PriceRange != Price.NotSet);

        var filterData = viewModel.ShowFilter
            ? Keyboard.AddTextButton<CompactListQuery>(parameters: QueryParameter.WishFilterToggleUnclaimed)
            : null;

        if (viewModel.TotalCount > 1)
            AddSortLine(viewModel.SortProperty, viewModel.Descending);

        Text.Table(table =>
        {
            var headerCells = new List<Action<MessageText>>
            {
                cell =>
                {
                    cell.Verbatim("Виш ");

                    if (filterData is not null)
                        cell.Button(viewModel.OnlyUnclaimed ? "Без брони" : "Все", filterData);
                },
            };

            if (showPrice)
            {
                table.Align(TableAlign.Left, TableAlign.Right);
                headerCells.Add(cell => cell.Verbatim("Цена"));
            }
            else
            {
                table.Align(TableAlign.Left);
            }

            table.Header([.. headerCells]);

            if (page.PageIndex > 0)
                AddRemainingRow(table, page.FirstIndex, showPrice);

            foreach (var wish in viewModel.Rows)
            {
                table.Row(cells =>
                {
                    cells.Add(cell => AddWishName(cell, wish));

                    if (showPrice)
                        cells.Add(cell => cell.Verbatim(MessageTextUtils.PriceToShortString(wish.PriceRange)));
                });
            }

            // Дальше есть ещё виши — строка-многоточие с числом оставшихся
            var remaining = viewModel.FilteredCount - (page.FirstIndex + page.Count);
            if (remaining > 0)
                AddRemainingRow(table, remaining, showPrice);
        });
    }

    /// <summary>
    /// Строка «Сортировка: [свойство] [направление]» — кнопки переключают режим.
    /// Обе кнопки живут в тексте, поэтому регистрируются через <c>AddTextButton</c>.
    /// </summary>
    private void AddSortLine(SortProperty sortProperty, bool descending)
    {
        var sortByDate = sortProperty == SortProperty.Default;

        var switchSortData = Keyboard.AddTextButton<CompactListQuery>(parameters: QueryParameter.ChangeWishSortProperty);
        var directionData = Keyboard.AddTextButton<CompactListQuery>(parameters: QueryParameter.ChangeWishSortOrder);

        var sortPropertyCaption = sortByDate ? "По дате" : "По цене";

        var sortOrderCaption = (sortByDate, descending) switch
        {
            (true, false) => "От старых к новым",
            (true, true) => "От новых к старым",
            (false, false) => "От дешёвых к дорогим",
            (false, true) => "От дорогих к дешёвым",
        };

        Text.Verbatim("Сортировка: ");
        Text.Button(sortPropertyCaption, switchSortData);
        Text.Verbatim(" ").Button(sortOrderCaption, directionData);
        Text.BlockBreak();
    }

    /// <summary>
    /// Строка «ещё N вишей…» — обычный текст, а не кнопка: нажатие на неё приходило
    /// битыми callback-данными (HTML-экранирование '&amp;' в tg-button), а листание и так
    /// есть кнопками клавиатуры «Страница N ➡️» / «⬅️ N». Склонение — родительный падеж
    /// («ещё 3 вишей»), как в списке было изначально.
    /// </summary>
    private static void AddRemainingRow(TableBuilder table, int wishesCount, bool showPrice) =>
        TextListMessageUtils.AddRemainingRow(
            table,
            TextListMessageUtils.RemainingCaption(wishesCount, PluralUtils.WishesGenitive),
            showPrice ? 2 : 1);

    /// <summary>
    /// Название ссылкой. У забронированного виша над названием идёт слово БРОНЬ
    /// (ссылка на забронировавшего), а само название зачёркнуто.
    /// </summary>
    private static void AddWishName(MessageText text, CompactWishRow wish)
    {
        if (wish.Claimer is not null)
            AddMention(text.Verbatim("\U0001f512 "), wish.Claimer).CellLineBreak();

        // Миниатюра перед названием выравнивает картинки в таблице.
        if (wish.HasMedia)
            text.MediaEmoji(wish.EmojiId).Verbatim(" ");

        text.InlineUrl(name =>
        {
            if (wish.Claimer is not null)
                name.Strikethrough(wish.Name);
            else
                name.Verbatim(wish.Name);
        }, wish.DeepLink);

        if (wish.IsPermanent)
            text.Verbatim(" \u2b50");

        if (wish.HasDescription)
            text.Verbatim(" \U0001f4ac");

        if (wish.FirstLink is not null)
            text.Verbatim(" ").InlineUrl("\U0001f310", wish.FirstLink);
    }

    private static MessageText AddMention(MessageText text, CompactListMention mention) =>
        string.IsNullOrEmpty(mention.Tag)
            ? text.InlineMention(mention.Name, mention.TelegramId)
            : text.InlineMention(mention.Name, mention.Tag);
}
