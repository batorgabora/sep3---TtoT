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

        if (httpResponse.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return "your login has expired, please log in again";
        }
        if (!httpResponse.IsSuccessStatusCode)
        {
            return await httpResponse.Content.ReadAsStringAsync();
        }

        return null;
    }

    public async Task<string?> UpdateAsync(int id, UpdateItemDto item)
    {
        HttpResponseMessage httpResponse = await client.PutAsJsonAsync($"items/{id}", item);

        if (httpResponse.StatusCode == HttpStatusCode.Unauthorized)
        {
            return "your login has expired, please log in again";
        }
        if (!httpResponse.IsSuccessStatusCode)
        {
            return await httpResponse.Content.ReadAsStringAsync();
        }

        return null;
    }
}