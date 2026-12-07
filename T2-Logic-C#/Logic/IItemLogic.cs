using TtoT_Logic_Server.Dtos;

namespace TtoT_Logic_Server.Logic;

public interface IItemLogic
{
    Task<List<ItemDto>> GetAllAsync();
    Task<ItemPageDto> GetPageAsync(ItemQueryDto query);
    Task<List<UploaderDto>> SearchUploadersAsync(string? query);
    Task<ItemDto?> GetByIdAsync(int id);
    Task<ItemDto> CreateAsync(CreateItemDto item);
    Task<ItemDto> UpdateAsync(int id, UpdateItemDto item, int currentUserId);
    Task<ItemDto> SetGoneAsync(int id, bool gone);
    Task DeleteAsync(int id, int currentUserId);
}