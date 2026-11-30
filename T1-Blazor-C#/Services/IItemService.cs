using TtoT_Blazor.Models;

namespace TtoT_Blazor.Services;

public interface IItemService
{
    Task<List<ItemDto>> GetAllAsync();
    Task<ItemDto?> GetByIdAsync(int id);
    Task<string?> CreateAsync(CreateItemDto item);
    Task<string?> UpdateAsync(int id, UpdateItemDto item, int currentUserId);
}