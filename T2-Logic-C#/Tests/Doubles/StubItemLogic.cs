using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;

namespace TtoT_Logic_Server.Tests.Doubles;

public class StubItemLogic : IItemLogic
{
    public ItemDto? Item { get; set; }
    public Exception? Error { get; set; }
    public CreateItemDto? Created { get; private set; }

    public Task<List<ItemDto>> GetAllAsync() => Answer(new List<ItemDto>());

    public Task<ItemPageDto> GetPageAsync(ItemQueryDto query) => Answer(new ItemPageDto());

    public Task<List<UploaderDto>> SearchUploadersAsync(string? query) => Answer(new List<UploaderDto>());

    public Task<ItemDto?> GetByIdAsync(int id) => Answer(Item);

    public Task<ItemDto> CreateAsync(CreateItemDto item)
    {
        Created = item;
        return Answer(new ItemDto());
    }

    public Task<ItemDto> UpdateAsync(int id, UpdateItemDto item, int currentUserId) => Answer(new ItemDto());

    public Task<ItemDto> SetGoneAsync(int id, bool gone) => Answer(new ItemDto());

    public Task DeleteAsync(int id, int currentUserId) => Answer(true);

    private Task<T> Answer<T>(T value) =>
        Error == null ? Task.FromResult(value) : Task.FromException<T>(Error);
}
