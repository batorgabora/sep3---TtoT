using System.Globalization;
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

    public async Task<ItemPageDto> GetPageAsync(ItemQuery query, CancellationToken cancellationToken = default)
    {
        var parts = new List<string>
        {
            $"page={query.Page}",
            $"pageSize={query.PageSize}",
            $"sort={Uri.EscapeDataString(query.Sort)}"
        };

        void Add(string name, string? value)
        {
            if (!string.IsNullOrEmpty(value)) parts.Add($"{name}={Uri.EscapeDataString(value)}");
        }

        Add("search", query.Search);
        Add("dateFrom", query.DateFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Add("dateTo", query.DateTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Add("categoryId", query.CategoryId?.ToString(CultureInfo.InvariantCulture));
        Add("uploaderId", query.UploaderId?.ToString(CultureInfo.InvariantCulture));
        Add("nearLat", query.NearLat?.ToString(CultureInfo.InvariantCulture));
        Add("nearLng", query.NearLng?.ToString(CultureInfo.InvariantCulture));
        Add("radiusKm", query.RadiusKm?.ToString(CultureInfo.InvariantCulture));

        HttpResponseMessage response = await client.GetAsync("items/page?" + string.Join("&", parts), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            string content = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new Exception(string.IsNullOrWhiteSpace(content) ? "items didn't load, krill issue" : content);
        }

        return await response.Content.ReadFromJsonAsync<ItemPageDto>(cancellationToken) ?? new ItemPageDto();
    }

    public async Task<List<UploaderDto>> SearchUploadersAsync(string search, CancellationToken cancellationToken = default)
    {
        List<UploaderDto>? users = await client.GetFromJsonAsync<List<UploaderDto>>(
            "items/uploaders?search=" + Uri.EscapeDataString(search), cancellationToken);
        return users ?? new List<UploaderDto>();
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
            return "login went bad, do it again c:";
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
            return "login went bad, do it again c:";
        }
        if (!httpResponse.IsSuccessStatusCode)
        {
            return await httpResponse.Content.ReadAsStringAsync();
        }

        return null;
    }

    public async Task<(ItemDto? Item, string? Error)> SetGoneAsync(int id, bool gone)
    {
        HttpResponseMessage response = gone
            ? await client.PostAsync($"items/{id}/gone", null)
            : await client.DeleteAsync($"items/{id}/gone");

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return (null, "login went bad, do it again c:");
        }
        if (!response.IsSuccessStatusCode)
        {
            return (null, await response.Content.ReadAsStringAsync());
        }

        return (await response.Content.ReadFromJsonAsync<ItemDto>(), null);
    }

    public async Task<string?> DeleteAsync(int id)
    {
        HttpResponseMessage response = await client.DeleteAsync($"items/{id}");

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return "login went bad, do it again c:";
        }
        if (!response.IsSuccessStatusCode)
        {
            string content = await response.Content.ReadAsStringAsync();
            return string.IsNullOrWhiteSpace(content) ? "item didn't delete, krill issue" : content;
        }

        return null;
    }
}
