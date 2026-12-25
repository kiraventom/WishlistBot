namespace WishlistBot.Model.User;

/// <summary>Кусок списка, который попал на текущую страницу.</summary>
public readonly record struct ListPage(int PageIndex, int FirstIndex, int Count)
{
    public int LastIndex => FirstIndex + Count - 1;

    internal const int TableRowsPerPage = 10;

    internal static int GetPageIndex(int itemIndex, int itemsPerPage) =>
        Math.Max(itemIndex, 0) / itemsPerPage;
}
