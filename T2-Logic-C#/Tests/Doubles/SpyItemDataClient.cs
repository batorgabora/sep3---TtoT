using TtoT_Logic_Server.Data;
using TtoT_Logic_Server.Dtos;

namespace TtoT_Logic_Server.Tests.Doubles;

public class SpyItemDataClient : IItemDataClient
{
    public List<ItemDto> Items { get; set; } = new();
    public ItemQueryDto? PageQuery { get; private set; }
    public CreateItemDto? Created { get; private set; }
    public UpdateItemDto? Updated { get; private set; }
    public int? DeletedId { get; private set; }

    public Task<List<ItemDto>> GetAllAsync() => Task.FromResult(Items);

    public Task<ItemPageDto> GetPageAsync(ItemQueryDto query)
    {
        PageQuery = query;
        return Task.FromResult(new ItemPageDto());
    }

    public Task<ItemDto?> GetByIdAsync(int id) => Task.FromResult(Items.FirstOrDefault(i => i.Id == id));

    public Task<List<UploaderDto>> SearchUploadersAsync(string query, int limit) =>
        Task.FromResult(new List<UploaderDto>());

    public Task<ItemDto> CreateAsync(CreateItemDto item)
    {
        Created = item;
        return Task.FromResult(new ItemDto { Name = item.Name });
    }

    public Task<ItemDto> UpdateAsync(int id, UpdateItemDto item)
    {
        Updated = item;
        return Task.FromResult(new ItemDto { Id = id, Name = item.Name });
    }

    public Task<ItemDto> SetGoneAsync(int id, bool gone) => Task.FromResult(new ItemDto { Id = id });

    public Task DeleteAsync(int id)
    {
        DeletedId = id;
        return Task.CompletedTask;
    }
}
