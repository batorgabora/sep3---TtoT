using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using TtoT_Blazor.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace TtoT_Blazor.Services;

public class SimpleAuthProvider : AuthenticationStateProvider
{
    private const string StorageKey = "ttot-token";

    private readonly HttpClient client;
    private readonly ProtectedLocalStorage storage;
    private static readonly JsonSerializerOptions jsonOptions = new() { PropertyNameCaseInsensitive = true };

    private ClaimsPrincipal currentUser = new(new ClaimsIdentity());

    public bool HasRestored { get; private set; }

    public SimpleAuthProvider(HttpClient client, ProtectedLocalStorage storage)
    {
        this.client = client;
        this.storage = storage;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(new AuthenticationState(currentUser));
    }

    public async Task RestoreAsync()
    {
        if (HasRestored) return;

        try
        {
            ProtectedBrowserStorageResult<string> result = await storage.GetAsync<string>(StorageKey);
            if (result.Success && !string.IsNullOrEmpty(result.Value))
            {
                if (!TryUseToken(result.Value))
                {
                    await storage.DeleteAsync(StorageKey);
                }
            }
        }
        catch (Exception)
        {
            try { await storage.DeleteAsync(StorageKey); } catch { }
        }

        HasRestored = true;
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task<bool> LoginAsync(string userName, string password)
    {
        LoginRequestDto request = new() { UserName = userName, Password = password };
        HttpResponseMessage httpResponse = await client.PostAsJsonAsync("auth/login", request);

        if (!httpResponse.IsSuccessStatusCode)
        {
            return false;
        }

        string response = await httpResponse.Content.ReadAsStringAsync();
        LoginResponseDto login = JsonSerializer.Deserialize<LoginResponseDto>(response, jsonOptions)!;

        if (!TryUseToken(login.Token))
        {
            return false;
        }
        HasRestored = true;

        try
        {
            await storage.SetAsync(StorageKey, login.Token);
        }
        catch (Exception)
        {
        }

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        return true;
    }

    public async Task<string?> RegisterAsync(string userName, string password, string confirmPassword)
    {
        RegisterRequestDto request = new() { UserName = userName, Password = password, ConfirmPassword = confirmPassword };
        HttpResponseMessage httpResponse = await client.PostAsJsonAsync("auth/register", request);

        if (!httpResponse.IsSuccessStatusCode)
        {
            return await httpResponse.Content.ReadAsStringAsync();
        }

        await LoginAsync(userName, password);
        return null;
    }

    public async Task LogoutAsync()
    {
        currentUser = new ClaimsPrincipal(new ClaimsIdentity());
        client.DefaultRequestHeaders.Authorization = null;
        try { await storage.DeleteAsync(StorageKey); } catch { }
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public int? GetCurrentUserId()
    {
        string? idClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return idClaim is null ? null : int.Parse(idClaim);
    }

    private bool TryUseToken(string token)
    {
        List<Claim>? claims = ReadClaims(token);
        if (claims == null)
        {
            return false;
        }

        currentUser = new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return true;
    }

    private static List<Claim>? ReadClaims(string token)
    {
        try
        {
            string[] parts = token.Split('.');
            if (parts.Length != 3) return null;

            string payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

            using JsonDocument doc = JsonDocument.Parse(Convert.FromBase64String(payload));
            JsonElement root = doc.RootElement;

            if (root.TryGetProperty("exp", out JsonElement exp) &&
                DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64()) <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            if (!root.TryGetProperty(ClaimTypes.NameIdentifier, out JsonElement id) ||
                !root.TryGetProperty(ClaimTypes.Name, out JsonElement name))
            {
                return null;
            }

            return new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, id.ToString()),
                new(ClaimTypes.Name, name.GetString() ?? "")
            };
        }
        catch (Exception)
        {
            return null;
        }
    }
}
