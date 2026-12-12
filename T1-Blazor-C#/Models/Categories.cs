namespace TtoT_Blazor.Models;

// mirrors the ttot.category table (ids must match the database)
public static class Categories
{
    // id -> name, used by the dropdowns, the map and the item page
    public static readonly Dictionary<int, string> All = new()
    {
        { 1, "furniture" },
        { 2, "electronics & appliances" },
        { 3, "books & media" },
        { 4, "clothes & shoes" },
        { 5, "kitchen" },
        { 6, "plants & garden" },
        { 7, "sports & outdoors" },
        { 8, "tools & diy" },
        { 9, "toys & games" },
        { 10, "other" },
    };

    // id -> picture in wwwroot, shown when you open an item
    private static readonly Dictionary<int, string> Pictures = new()
    {
        { 1, "resources/categories/furniture.png" },
        { 2, "resources/categories/electronics.png" },
        { 3, "resources/categories/books.png" },
        { 4, "resources/categories/clothes.png" },
        { 5, "resources/categories/kitchen.png" },
        { 6, "resources/categories/plants.png" },
        { 7, "resources/categories/sports.png" },
        { 8, "resources/categories/tools.png" },
        { 9, "resources/categories/toys.png" },
        { 10, "resources/categories/other.png" },
    };

    public static string NameOf(int id) =>
        All.TryGetValue(id, out var name) ? name : $"category {id}";

    // null if the category has no picture
    public static string? PictureOf(int id) =>
        Pictures.TryGetValue(id, out var path) ? path : null;
}