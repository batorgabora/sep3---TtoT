using System.Globalization;
using System.Net;
using TtoT_Blazor.Models;
using TtoT_Blazor.Services;
using TtoT_Blazor.Tests.Doubles;

namespace TtoT_Blazor.Tests.Services;

public class HttpItemServiceTests
{
    private const string LoginError = "login went bad, do it again c:";
    private const string Chair = """{"id":1,"name":"chair","uploadDate":"2026-11-02"}""";

    private readonly StubHttpHandler t2 = new();
    private readonly HttpItemService service;

    public HttpItemServiceTests()
    {
        service = new HttpItemService(new HttpClient(t2) { BaseAddress = new Uri("http://t2/") });
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    public async Task GetAllZero(string body)
    {
        t2.Body = body;

        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task GetAllOne()
    {
        t2.Body = $"[{Chair}]";

        ItemDto item = Assert.Single(await service.GetAllAsync());

        Assert.Equal("/items", t2.Url);
        Assert.Equal("chair", item.Name);
        Assert.Equal(new DateOnly(2026, 11, 2), item.UploadDate);
    }

    [Fact]
    public async Task GetPageZeroEmptyFiltersAreLeftOut()
    {
        t2.Body = "{}";

        await service.GetPageAsync(new ItemQuery { Search = "" });

        Assert.Equal("/items/page?page=1&pageSize=15&sort=newest", t2.Url);
    }

    [Fact]
    public async Task GetPageOneSpecialCharactersAreEscaped()
    {
        t2.Body = $$"""{"items":[{{Chair}}],"totalCount":1}""";

        ItemPageDto page = await service.GetPageAsync(new ItemQuery { Search = "chair & table" });

        Assert.EndsWith("&search=chair%20%26%20table", t2.Url);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal("chair", Assert.Single(page.Items).Name);
    }

    [Fact]
    public async Task GetPageManyFilters()
    {
        t2.Body = "{}";

        await service.GetPageAsync(new ItemQuery
        {
            Page = 2, PageSize = 20, Sort = "closest", CategoryId = 3, UploaderId = 7,
            DateFrom = new DateOnly(2026, 11, 1), DateTo = new DateOnly(2026, 11, 30),
            NearLat = 55.86, NearLng = 9.85, RadiusKm = 10
        });

        Assert.Equal("/items/page?page=2&pageSize=20&sort=closest&dateFrom=2026-11-01&dateTo=2026-11-30"
            + "&categoryId=3&uploaderId=7&nearLat=55.86&nearLng=9.85&radiusKm=10", t2.Url);
    }

    [Fact]
    public async Task GetPageBoundaryDanishComputerStillSendsADot()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("da-DK") { NumberFormat = { NumberDecimalSeparator = "," } };
        t2.Body = "{}";
        try
        {
            await service.GetPageAsync(new ItemQuery { NearLat = 55.86, NearLng = 9.85 });
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }

        Assert.EndsWith("&nearLat=55.86&nearLng=9.85", t2.Url);
    }

    [Theory]
    [InlineData("radius must be positive", "radius must be positive")]
    [InlineData("", "items didn't load, krill issue")]
    public async Task GetPageException(string body, string message)
    {
        t2.StatusCode = HttpStatusCode.BadRequest;
        t2.Body = body;

        Exception error = await Assert.ThrowsAsync<Exception>(() => service.GetPageAsync(new ItemQuery()));

        Assert.Equal(message, error.Message);
    }

    [Fact]
    public async Task SearchUploadersZero()
    {
        t2.Body = "[]";

        Assert.Empty(await service.SearchUploadersAsync("nobody"));
    }

    [Fact]
    public async Task SearchUploadersOne()
    {
        t2.Body = """[{"id":7,"userName":"victor","itemCount":3}]""";

        UploaderDto user = Assert.Single(await service.SearchUploadersAsync("v&b"));

        Assert.Equal("/items/uploaders?search=v%26b", t2.Url);
        Assert.Equal("victor", user.UserName);
    }

    [Fact]
    public async Task GetByIdZero()
    {
        t2.StatusCode = HttpStatusCode.NotFound;

        Assert.Null(await service.GetByIdAsync(1));
    }

    [Fact]
    public async Task GetByIdOne()
    {
        t2.Body = Chair;

        ItemDto? item = await service.GetByIdAsync(1);

        Assert.Equal("/items/1", t2.Url);
        Assert.Equal("chair", item!.Name);
    }

    [Fact]
    public async Task GetByIdException()
    {
        t2.StatusCode = HttpStatusCode.InternalServerError;
        t2.Body = "t3 is down";

        Exception error = await Assert.ThrowsAsync<Exception>(() => service.GetByIdAsync(1));

        Assert.Equal("t3 is down", error.Message);
    }

    [Fact]
    public async Task CreateOneReturnsNoError()
    {
        Assert.Null(await service.CreateAsync(new CreateItemDto { Name = "chair" }));

        Assert.Equal(HttpMethod.Post, t2.Method);
        Assert.Equal("/items", t2.Url);
        Assert.Contains("\"name\":\"chair\"", t2.SentBody);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "", LoginError)]
    [InlineData(HttpStatusCode.BadRequest, "name is required", "name is required")]
    public async Task CreateException(HttpStatusCode status, string body, string message)
    {
        t2.StatusCode = status;
        t2.Body = body;

        Assert.Equal(message, await service.CreateAsync(new CreateItemDto()));
    }

    [Fact]
    public async Task UpdateOneReturnsNoError()
    {
        Assert.Null(await service.UpdateAsync(1, new UpdateItemDto { Name = "table" }));

        Assert.Equal(HttpMethod.Put, t2.Method);
        Assert.Equal("/items/1", t2.Url);
        Assert.Contains("\"name\":\"table\"", t2.SentBody);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "", LoginError)]
    [InlineData(HttpStatusCode.Forbidden, "you can only edit your own items", "you can only edit your own items")]
    public async Task UpdateException(HttpStatusCode status, string body, string message)
    {
        t2.StatusCode = status;
        t2.Body = body;

        Assert.Equal(message, await service.UpdateAsync(1, new UpdateItemDto()));
    }

    [Theory]
    [InlineData(true, "POST")]
    [InlineData(false, "DELETE")]
    public async Task SetGoneOne(bool gone, string method)
    {
        t2.Body = Chair;

        (ItemDto? item, string? error) = await service.SetGoneAsync(1, gone);

        Assert.Equal(method, t2.Method!.Method);
        Assert.Equal("/items/1/gone", t2.Url);
        Assert.Equal(1, item!.Id);
        Assert.Null(error);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "", LoginError)]
    [InlineData(HttpStatusCode.NotFound, "item with id 1 not found", "item with id 1 not found")]
    public async Task SetGoneException(HttpStatusCode status, string body, string message)
    {
        t2.StatusCode = status;
        t2.Body = body;

        (ItemDto? item, string? error) = await service.SetGoneAsync(1, true);

        Assert.Null(item);
        Assert.Equal(message, error);
    }

    [Fact]
    public async Task DeleteOneReturnsNoError()
    {
        t2.StatusCode = HttpStatusCode.NoContent;

        Assert.Null(await service.DeleteAsync(1));

        Assert.Equal(HttpMethod.Delete, t2.Method);
        Assert.Equal("/items/1", t2.Url);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "", LoginError)]
    [InlineData(HttpStatusCode.Forbidden, "you can only delete your own items", "you can only delete your own items")]
    [InlineData(HttpStatusCode.InternalServerError, "", "item didn't delete, krill issue")]
    public async Task DeleteException(HttpStatusCode status, string body, string message)
    {
        t2.StatusCode = status;
        t2.Body = body;

        Assert.Equal(message, await service.DeleteAsync(1));
    }
}
