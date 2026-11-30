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

    private async Task AddUploaderNamesAsync(List<ItemDto> items)
    {
        Dictionary<int, string?> names = new();

        foreach (int id in items.Select(i => i.UploaderId).Where(id => id > 0).Distinct())
        {
            User? user = await userDataClient.GetByIdAsync(id);
            names[id] = user?.UserName;
        }

        foreach (ItemDto item in items)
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
            UploaderId = m.UploaderId
        };
    }
}