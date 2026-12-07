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

    private static readonly string[] AllowedSorts = { "newest", "oldest", "name", "closest" };

    public async Task<ItemPageDto> GetPageAsync(ItemQueryDto query)
    {
        query.Page = Math.Max(1, query.Page);
        query.PageSize = Math.Clamp(query.PageSize, 1, 100);
        query.Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        query.Sort = AllowedSorts.Contains(query.Sort) ? query.Sort : "newest";

        if (query.CategoryId <= 0) query.CategoryId = null;
        if (query.UploaderId <= 0) query.UploaderId = null;

        if (query.DateFrom != null && query.DateTo != null && query.DateFrom > query.DateTo)
        {
            throw new ArgumentException("range is backwards, start date before end date dumbo");
        }

        if ((query.NearLat == null) != (query.NearLng == null))
        {
            throw new ArgumentException("nearLat and nearLng must be given together");
        }
        if (query.NearLat is < -90 or > 90 || query.NearLng is < -180 or > 180)
        {
            throw new ArgumentException("location is out of range");
        }
        if (query.RadiusKm is <= 0)
        {
            throw new ArgumentException("radius must be positive");
        }

        return await dataClient.GetPageAsync(query);
    }

    public async Task<List<UploaderDto>> SearchUploadersAsync(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new List<UploaderDto>();
        }
        return await dataClient.SearchUploadersAsync(query.Trim(), 8);
    }

    public async Task<ItemDto?> GetByIdAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await dataClient.GetByIdAsync(id);
    }

    public async Task<ItemDto> CreateAsync(CreateItemDto item)
    {
        if (item.UploaderId <= 0)
        {
            throw new ArgumentException("gotta log in to roll with the big logs");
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

    public async Task<ItemDto> SetGoneAsync(int id, bool gone)
    {
        if (id <= 0)
        {
            throw new KeyNotFoundException($"item with id {id} not found");
        }
        return await dataClient.SetGoneAsync(id, gone);
    }

    public async Task DeleteAsync(int id, int currentUserId)
    {
        ItemDto? existing = await GetByIdAsync(id);

        if (existing == null)
        {
            throw new KeyNotFoundException($"item with id {id} not found");
        }
        if (existing.UploaderId != currentUserId)
        {
            throw new UnauthorizedAccessException("you can only delete your own items");
        }

        await dataClient.DeleteAsync(id);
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