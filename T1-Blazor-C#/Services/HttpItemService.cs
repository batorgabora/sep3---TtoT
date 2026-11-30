using System.Net;
using System.Net.Http.Json;
using TtoT_Blazor.Models;

namespace TtoT_Blazor.Services;

public class HttpItemService : IItemService
{
    private readonly HttpClient client;

    public HttpItemService(HttpClient client)
    {
        this.client = client;
    }

    public async Task<List<ItemDto>> GetAllAsync()
    {
        List<ItemDto>? items = await client.GetFromJsonAsync<List<ItemDto>>("items");
        return items ?? new List<ItemDto>();
    }

    public async Task<ItemDto?> GetByIdAsync(int id)
    {
        HttpResponseMessage response = await client.GetAsync($"items/{id}");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            string content = await response.Content.ReadAsStringAsync();
            throw new Exception(content);
        }

        return await response.Content.ReadFromJsonAsync<ItemDto>();
    }

    public async Task<string?> CreateAsync(CreateItemDto item)
    {
        HttpResponseMessage httpResponse = await client.PostAsJsonAsync("items", item);

        if (!httpResponse.IsSuccessStatusCode)
        {
            return await httpResponse.Content.ReadAsStringAsync();
        }

        return null;
    }

    public async Task<string?> UpdateAsync(int id, UpdateItemDto item, int currentUserId)
    {
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Put, $"items/{id}");
        request.Content = JsonContent.Create(item);

        // TEMPORARY until JWT is in: tells the server who is editing.
        // remove this header and the currentUserId parameter once tokens are sent automatically
        request.Headers.Add("X-User-Id", currentUserId.ToString());

        HttpResponseMessage response = await client.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return await response.Content.ReadAsStringAsync();
        }

        return null;
    }
}