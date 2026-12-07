using System.Globalization;
using Grpc.Core;
using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Grpc;
using TtoT_Logic_Server.Models;

namespace TtoT_Logic_Server.Data;

public class GrpcItemDataClient : IItemDataClient
{
    private readonly ItemService.ItemServiceClient client;
    private readonly IUserDataClient userDataClient;

    public GrpcItemDataClient(ItemService.ItemServiceClient client, IUserDataClient userDataClient)
    {
        this.client = client;
        this.userDataClient = userDataClient;
    }

    public async Task<List<ItemDto>> GetAllAsync()
    {
        ItemList reply = await client.GetAllItemsAsync(new GetAllItemsRequest());

        List<ItemDto> items = reply.Items.Select(ToDto).ToList();
        await AddUploaderNamesAsync(items);
        return items;
    }

    public async Task<ItemPageDto> GetPageAsync(ItemQueryDto query)
    {
        GetItemsPageRequest request = new()
        {
            Page = query.Page,
            PageSize = query.PageSize,
            Search = query.Search ?? "",
            DateFrom = query.DateFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
            DateTo = query.DateTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
            CategoryId = query.CategoryId ?? 0,
            UploaderId = query.UploaderId ?? 0,
            HasNear = query.NearLat != null && query.NearLng != null,
            NearLat = query.NearLat ?? 0,
            NearLng = query.NearLng ?? 0,
            RadiusKm = query.RadiusKm ?? 0,
            Sort = query.Sort ?? "newest"
        };

        ItemPage reply = await client.GetItemsPageAsync(request);

        List<ItemDto> items = reply.Items.Select(ToDto).ToList();
        await AddUploaderNamesAsync(items);

        return new ItemPageDto
        {
            Items = items,
            TotalCount = reply.TotalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public async Task<ItemDto?> GetByIdAsync(int id)
    {
        ItemMessage reply;
        try
        {
            reply = await client.GetItemByIdAsync(new GetItemByIdRequest { Id = id });
        }
        catch (RpcException e) when (e.StatusCode == StatusCode.NotFound)
        {
            return null;
        }

        ItemDto item = ToDto(reply);
        await AddUploaderNamesAsync(new List<ItemDto> { item });
        return item;
    }

    public async Task<List<UploaderDto>> SearchUploadersAsync(string query, int limit)
    {
        UploaderList reply = await client.SearchUploadersAsync(new SearchUploadersRequest
        {
            Query = query,
            Limit = limit
        });

        return reply.Uploaders.Select(u => new UploaderDto
        {
            Id = u.Id,
            UserName = u.Username,
            ItemCount = u.ItemCount
        }).ToList();
    }

    public async Task<ItemDto> CreateAsync(CreateItemDto item)
    {
        ItemMessage reply = await client.CreateItemAsync(new CreateItemRequest
        {
            Name = item.Name,
            Description = item.Description ?? "",
            CategoryId = item.CategoryId,
            Location = item.Location ?? "",
            Latitude = (double)(item.Latitude ?? 0),
            Longitude = (double)(item.Longitude ?? 0),
            UploaderId = item.UploaderId
        });

        ItemDto created = ToDto(reply);
        await AddUploaderNamesAsync(new List<ItemDto> { created });
        return created;
    }

    public async Task<ItemDto> UpdateAsync(int id, UpdateItemDto item)
    {
        ItemMessage reply;

        try
        {
            reply = await client.UpdateItemAsync(new UpdateItemRequest
            {
                Id = id,
                Name = item.Name,
                Description = item.Description ?? "",
                CategoryId = item.CategoryId,
                Location = item.Location ?? "",
                Latitude = (double)(item.Latitude ?? 0),
                Longitude = (double)(item.Longitude ?? 0)
            });
        }
        catch (RpcException e) when (e.StatusCode == StatusCode.NotFound)
        {
            throw new KeyNotFoundException($"item with id {id} not found");
        }

        ItemDto updated = ToDto(reply);
        await AddUploaderNamesAsync(new List<ItemDto> { updated });
        return updated;
    }

    public async Task<ItemDto> SetGoneAsync(int id, bool gone)
    {
        ItemMessage reply;
        try
        {
            reply = await client.SetItemGoneAsync(new SetItemGoneRequest { Id = id, Gone = gone });
        }
        catch (RpcException e) when (e.StatusCode == StatusCode.NotFound)
        {
            throw new KeyNotFoundException($"item with id {id} not found");
        }

        ItemDto item = ToDto(reply);
        await AddUploaderNamesAsync(new List<ItemDto> { item });
        return item;
    }

    public async Task DeleteAsync(int id)
    {
        try
        {
            await client.DeleteItemAsync(new DeleteItemRequest { Id = id });
        }
        catch (RpcException e) when (e.StatusCode == StatusCode.NotFound)
        {
            throw new KeyNotFoundException($"item with id {id} not found");
        }
    }

    private async Task AddUploaderNamesAsync(List<ItemDto> items)
    {
        List<ItemDto> missing = items.Where(i => string.IsNullOrEmpty(i.UploaderUsername)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        Dictionary<int, string?> names = new();

        foreach (int id in missing.Select(i => i.UploaderId).Where(id => id > 0).Distinct())
        {
            User? user = await userDataClient.GetByIdAsync(id);
            names[id] = user?.UserName;
        }

        foreach (ItemDto item in missing)
        {
            item.UploaderUsername = names.GetValueOrDefault(item.UploaderId);
        }
    }

    private static ItemDto ToDto(ItemMessage m)
    {
        return new ItemDto
        {
            Id = m.Id,
            Name = m.Name,
            Description = m.Description,
            CategoryId = m.CategoryId,
            UploadDate = DateOnly.Parse(m.UploadDate, CultureInfo.InvariantCulture),
            Location = m.Location,
            Latitude = (decimal)m.Latitude,
            Longitude = (decimal)m.Longitude,
            UploaderId = m.UploaderId,
            UploaderUsername = string.IsNullOrEmpty(m.UploaderUsername) ? null : m.UploaderUsername,
            GoneAt = string.IsNullOrEmpty(m.GoneAt)
                ? null
                : DateTimeOffset.Parse(m.GoneAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)
        };
    }
}