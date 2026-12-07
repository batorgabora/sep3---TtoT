using TtoT_Blazor.Models;

namespace TtoT_Blazor.Services;

public interface IItemService
{
    Task<List<ItemDto>> GetAllAsync();
    Task<ItemPageDto> GetPageAsync(ItemQuery query, CancellationToken cancellationToken = default);
    Task<List<UploaderDto>> SearchUploadersAsync(string search, CancellationToken cancellationToken = default);
    Task<ItemDto?> GetByIdAsync(int id);
    Task<string?> CreateAsync(CreateItemDto item);
    Task<string?> UpdateAsync(int id, UpdateItemDto item);
    Task<(ItemDto? Item, string? Error)> SetGoneAsync(int id, bool gone);
    Task<string?> DeleteAsync(int id);
}