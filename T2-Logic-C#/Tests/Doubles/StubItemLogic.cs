using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;

namespace TtoT_Logic_Server.Tests.Doubles;

public class StubItemLogic : IItemLogic
{
    public ItemDto? Item { get; set; }
    public Exception? Error { get; set; }

    public CreateItemDto? Created { get; private set; }
    public int? UserId { get; private set; }
    public bool? Gone { get; private set; }

    public Task<List<ItemDto>> GetAllAsync() => Answer(Item == null ? new List<ItemDto>() : new List<ItemDto> { Item });

    public Task<ItemPageDto> GetPageAsync(ItemQueryDto query) => Answer(new ItemPageDto());

    public Task<List<UploaderDto>> SearchUploadersAsync(string? query) => Answer(new List<UploaderDto>());

    public Task<ItemDto?> GetByIdAsync(int id) => Answer(Item);

    public Task<ItemDto> CreateAsync(CreateItemDto item)
    {
        Created = item;
        return Answer(Item!);
    }

    public Task<ItemDto> UpdateAsync(int id, UpdateItemDto item, int currentUserId)
    {
        UserId = currentUserId;
        return Answer(Item!);
    }

    public Task<ItemDto> SetGoneAsync(int id, bool gone)
    {
        Gone = gone;
        return Answer(Item!);
    }

    public Task DeleteAsync(int id, int currentUserId)
    {
        UserId = currentUserId;
        return Answer(true);
    }

    private Task<T> Answer<T>(T value) =>
        Error == null ? Task.FromResult(value) : Task.FromException<T>(Error);
}
