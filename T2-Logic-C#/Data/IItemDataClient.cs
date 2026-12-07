using TtoT_Logic_Server.Dtos;

namespace TtoT_Logic_Server.Data;

public interface IItemDataClient
{
    Task<List<ItemDto>> GetAllAsync();
    Task<ItemPageDto> GetPageAsync(ItemQueryDto query);
    Task<ItemDto?> GetByIdAsync(int id);
    Task<List<UploaderDto>> SearchUploadersAsync(string query, int limit);
    Task<ItemDto> CreateAsync(CreateItemDto item);
    Task<ItemDto> UpdateAsync(int id, UpdateItemDto item);
    Task<ItemDto> SetGoneAsync(int id, bool gone);
    Task DeleteAsync(int id);
}