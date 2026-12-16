using TtoT_Logic_Server.Data;
using TtoT_Logic_Server.Dtos;

namespace TtoT_Logic_Server.Tests.Doubles;

public class SpyItemDataClient : IItemDataClient
{
    public List<ItemDto> Items { get; set; } = new();
    public List<UploaderDto> Uploaders { get; set; } = new();

    public ItemQueryDto? PageQuery { get; private set; }
    public (string Query, int Limit)? UploaderSearch { get; private set; }
    public int? LookedUpId { get; private set; }
    public CreateItemDto? Created { get; private set; }
    public (int Id, UpdateItemDto Item)? Updated { get; private set; }
    public (int Id, bool Gone)? GoneCall { get; private set; }
    public List<int> DeletedIds { get; } = new();

    public Task<List<ItemDto>> GetAllAsync() => Task.FromResult(Items);

    public Task<ItemPageDto> GetPageAsync(ItemQueryDto query)
    {
        PageQuery = query;
        return Task.FromResult(new ItemPageDto { Items = Items, TotalCount = Items.Count });
    }

    public Task<ItemDto?> GetByIdAsync(int id)
    {
        LookedUpId = id;
        return Task.FromResult(Items.FirstOrDefault(i => i.Id == id));
    }

    public Task<List<UploaderDto>> SearchUploadersAsync(string query, int limit)
    {
        UploaderSearch = (query, limit);
        return Task.FromResult(Uploaders);
    }

    public Task<ItemDto> CreateAsync(CreateItemDto item)
    {
        Created = item;
        return Task.FromResult(new ItemDto { Id = 1, Name = item.Name });
    }

    public Task<ItemDto> UpdateAsync(int id, UpdateItemDto item)
    {
        Updated = (id, item);
        return Task.FromResult(new ItemDto { Id = id, Name = item.Name });
    }

    public Task<ItemDto> SetGoneAsync(int id, bool gone)
    {
        GoneCall = (id, gone);
        return Task.FromResult(new ItemDto { Id = id });
    }

    public Task DeleteAsync(int id)
    {
        DeletedIds.Add(id);
        return Task.CompletedTask;
    }
}
