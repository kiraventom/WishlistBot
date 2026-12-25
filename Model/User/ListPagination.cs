namespace WishlistBot.Model.User;

internal static class ListPagination
{
    public const int TableRowsPerPage = 10;

    public static int GetPageIndex(int itemIndex, int itemsPerPage) =>
        Math.Max(itemIndex, 0) / itemsPerPage;
}
