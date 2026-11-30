using TtoT_Logic_Server.Data;
using TtoT_Logic_Server.Dtos;

namespace TtoT_Logic_Server.Logic;

public class ItemLogic : IItemLogic
{
    private readonly IItemDataClient dataClient;

    public ItemLogic(IItemDataClient dataClient)
    {
        this.dataClient = dataClient;
    }

    public async Task<List<ItemDto>> GetAllAsync()
    {
        List<ItemDto> items = await dataClient.GetAllAsync();

        return items.OrderByDescending(item => item.UploadDate).ToList();
    }

    public async Task<ItemDto?> GetByIdAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        List<ItemDto> items = await dataClient.GetAllAsync();

        return items.FirstOrDefault(item => item.Id == id);
    }

    public async Task<ItemDto> CreateAsync(CreateItemDto item)
    {
        if (item.UploaderId <= 0)
        {
            throw new ArgumentException("you must be logged in to report an item");
        }

        ValidateFields(item.Name, item.CategoryId, item.Latitude, item.Longitude);

        item.Name = item.Name.Trim();
        return await dataClient.CreateAsync(item);
    }

    public async Task<ItemDto> UpdateAsync(int id, UpdateItemDto item, int currentUserId)
    {
        ItemDto? existing = await GetByIdAsync(id);

        if (existing == null)
        {
            throw new KeyNotFoundException($"item with id {id} not found");
        }
        if (existing.UploaderId != currentUserId)
        {
            throw new UnauthorizedAccessException("you can only edit your own items");
        }

        ValidateFields(item.Name, item.CategoryId, item.Latitude, item.Longitude);

        item.Name = item.Name.Trim();
        return await dataClient.UpdateAsync(id, item);
    }

    private static void ValidateFields(string? name, int categoryId, decimal? latitude, decimal? longitude)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("name is required");
        }
        if (categoryId <= 0)
        {
            throw new ArgumentException("category is required");
        }
        if (latitude is null || latitude < -90 || latitude > 90)
        {
            throw new ArgumentException("latitude must be between -90 and 90");
        }
        if (longitude is null || longitude < -180 || longitude > 180)
        {
            throw new ArgumentException("longitude must be between -180 and 180");
        }
    }
}