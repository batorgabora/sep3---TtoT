namespace TtoT_Blazor.Models;

//category mapping bs
public static class Categories
{
    public static readonly Dictionary<int, string> All = new()
    {
        { 1, "cuck chair" },
        { 2, "chud sofa" },
        { 3, "poker table" },
        { 4, "lamp (not to be touched on salvia)" },
        // can add more but i don wanan
    };

    public static string NameOf(int id) =>
        All.TryGetValue(id, out var name) ? name : $"category {id}";
}