using System.Net;
using TtoT_Blazor.Models;
using TtoT_Blazor.Services;
using TtoT_Blazor.Tests.Doubles;

namespace TtoT_Blazor.Tests.Services;

public class HttpItemServiceTests
{
    private readonly StubHttpHandler server = new();
    private readonly HttpItemService service;

    public HttpItemServiceTests()
    {
        service = new HttpItemService(new HttpClient(server) { BaseAddress = new Uri("http://test/") });
    }

    [Fact]
    public async Task GetAllZero()
    {
        server.Body = "[]";

        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task GetPageMany()
    {
        server.Body = "{}";

        await service.GetPageAsync(new ItemQuery { Search = "old chair", CategoryId = 1 });

        Assert.Equal("/items/page?page=1&pageSize=15&sort=newest&search=old%20chair&categoryId=1", server.Url);
    }

    [Fact]
    public async Task GetByIdZero()
    {
        server.StatusCode = HttpStatusCode.NotFound;

        Assert.Null(await service.GetByIdAsync(1));
    }

    [Fact]
    public async Task GetByIdOne()
    {
        server.Body = """{"id":1,"name":"chair"}""";

        ItemDto? item = await service.GetByIdAsync(1);

        Assert.Equal("chair", item!.Name);
    }

    [Fact]
    public async Task CreateOne()
    {
        Assert.Null(await service.CreateAsync(new CreateItemDto()));
    }

    [Fact]
    public async Task CreateException()
    {
        server.StatusCode = HttpStatusCode.BadRequest;
        server.Body = "name is required";

        Assert.Equal("name is required", await service.CreateAsync(new CreateItemDto()));
    }
}
