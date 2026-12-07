namespace TtoT_Logic_Server.Dtos;

public class ItemPageDto
{
    public List<ItemDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
