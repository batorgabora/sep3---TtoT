using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;
using TtoT_Logic_Server.Tests.Doubles;

namespace TtoT_Logic_Server.Tests.Logic;

public class ItemLogicTests
{
    private readonly SpyItemDataClient dataClient = new();
    private readonly ItemLogic logic;

    public ItemLogicTests()
    {
        logic = new ItemLogic(dataClient);
    }

    [Fact]
    public async Task GetAllZero()
    {
        Assert.Empty(await logic.GetAllAsync());
    }

    [Fact]
    public async Task GetAllManyNewestFirst()
    {
        dataClient.Items.Add(new ItemDto { Id = 1, UploadDate = new DateOnly(2026, 11, 2) });
        dataClient.Items.Add(new ItemDto { Id = 2, UploadDate = new DateOnly(2026, 12, 1) });

        List<ItemDto> result = await logic.GetAllAsync();

        Assert.Equal([2, 1], result.Select(item => item.Id));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(100, 100)]
    [InlineData(101, 100)]
    public async Task GetPageBoundaryPageSize(int asked, int used)
    {
        await logic.GetPageAsync(new ItemQueryDto { PageSize = asked });

        Assert.Equal(used, dataClient.PageQuery!.PageSize);
    }

    [Fact]
    public async Task CreateOne()
    {
        ItemDto result = await logic.CreateAsync(NewItem(" chair ", 55.86m));

        Assert.Equal("chair", result.Name);
    }

    [Theory]
    [InlineData(-90)]
    [InlineData(90)]
    public async Task CreateBoundaryLatitude(int latitude)
    {
        await logic.CreateAsync(NewItem("chair", latitude));

        Assert.NotNull(dataClient.Created);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("chair", -91)]
    [InlineData("chair", 91)]
    public async Task CreateException(string name, int latitude)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => logic.CreateAsync(NewItem(name, latitude)));
        Assert.Null(dataClient.Created);
    }

    [Fact]
    public async Task UpdateExceptionNotTheOwner()
    {
        dataClient.Items.Add(new ItemDto { Id = 1, UploaderId = 7 });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => logic.UpdateAsync(1, new UpdateItemDto(), 8));
        Assert.Null(dataClient.Updated);
    }

    [Fact]
    public async Task DeleteZero()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => logic.DeleteAsync(1, 7));
    }

    [Fact]
    public async Task DeleteOne()
    {
        dataClient.Items.Add(new ItemDto { Id = 1, UploaderId = 7 });

        await logic.DeleteAsync(1, 7);

        Assert.Equal(1, dataClient.DeletedId);
    }

    private static CreateItemDto NewItem(string name, decimal latitude) =>
        new() { Name = name, CategoryId = 1, Latitude = latitude, Longitude = 9.85m, UploaderId = 7 };
}
