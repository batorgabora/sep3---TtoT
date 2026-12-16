using TtoT_Logic_Server.Dtos;
using TtoT_Logic_Server.Logic;
using TtoT_Logic_Server.Tests.Doubles;

namespace TtoT_Logic_Server.Tests.Logic;

public class ItemLogicTests
{
    private const int Owner = 7;
    private const int SomeoneElse = 8;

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
    public async Task GetAllOne()
    {
        dataClient.Items = [Item(1)];

        List<ItemDto> result = await logic.GetAllAsync();

        Assert.Equal(1, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetAllManyNewestFirst()
    {
        dataClient.Items =
        [
            Item(1, uploaded: new DateOnly(2026, 11, 2)),
            Item(2, uploaded: new DateOnly(2026, 12, 1)),
            Item(3, uploaded: new DateOnly(2026, 10, 5))
        ];

        List<ItemDto> result = await logic.GetAllAsync();

        Assert.Equal([2, 1, 3], result.Select(i => i.Id));
    }

    [Fact]
    public async Task GetPageZeroEmptyFiltersAreRemoved()
    {
        await logic.GetPageAsync(new ItemQueryDto { Page = 0, PageSize = 0, Search = "  ", CategoryId = 0, UploaderId = 0 });

        ItemQueryDto sent = dataClient.PageQuery!;
        Assert.Equal(1, sent.Page);
        Assert.Equal(1, sent.PageSize);
        Assert.Null(sent.Search);
        Assert.Null(sent.CategoryId);
        Assert.Null(sent.UploaderId);
        Assert.Equal("newest", sent.Sort);
    }

    [Fact]
    public async Task GetPageOneSearchIsTrimmed()
    {
        await logic.GetPageAsync(new ItemQueryDto { Search = "  chair " });

        Assert.Equal("chair", dataClient.PageQuery!.Search);
    }

    [Fact]
    public async Task GetPageManyFiltersAreKept()
    {
        await logic.GetPageAsync(new ItemQueryDto
        {
            Page = 3, PageSize = 20, Search = "chair", CategoryId = 2, UploaderId = Owner,
            DateFrom = new DateOnly(2026, 11, 1), DateTo = new DateOnly(2026, 11, 30),
            NearLat = 55.86, NearLng = 9.85, RadiusKm = 10
        });

        ItemQueryDto sent = dataClient.PageQuery!;
        Assert.Equal(3, sent.Page);
        Assert.Equal(20, sent.PageSize);
        Assert.Equal("chair", sent.Search);
        Assert.Equal(2, sent.CategoryId);
        Assert.Equal(Owner, sent.UploaderId);
        Assert.Equal(new DateOnly(2026, 11, 1), sent.DateFrom);
        Assert.Equal(new DateOnly(2026, 11, 30), sent.DateTo);
        Assert.Equal(55.86, sent.NearLat);
        Assert.Equal(9.85, sent.NearLng);
        Assert.Equal(10, sent.RadiusKm);
    }

    [Theory]
    [InlineData("newest", "newest")]
    [InlineData("oldest", "oldest")]
    [InlineData("name", "name")]
    [InlineData("closest", "closest")]
    [InlineData("price", "newest")]
    [InlineData(null, "newest")]
    public async Task GetPageManySorts(string? asked, string used)
    {
        await logic.GetPageAsync(new ItemQueryDto { Sort = asked });

        Assert.Equal(used, dataClient.PageQuery!.Sort);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(99, 99)]
    [InlineData(100, 100)]
    [InlineData(101, 100)]
    public async Task GetPageBoundaryPageSize(int asked, int used)
    {
        await logic.GetPageAsync(new ItemQueryDto { PageSize = asked });

        Assert.Equal(used, dataClient.PageQuery!.PageSize);
    }

    [Fact]
    public async Task GetPageBoundarySameStartAndEndDate()
    {
        DateOnly day = new(2026, 11, 2);

        await logic.GetPageAsync(new ItemQueryDto { DateFrom = day, DateTo = day });

        Assert.NotNull(dataClient.PageQuery);
    }

    [Theory]
    [InlineData(-90, -180)]
    [InlineData(90, 180)]
    public async Task GetPageBoundaryLocationInside(double lat, double lng)
    {
        await logic.GetPageAsync(new ItemQueryDto { NearLat = lat, NearLng = lng });

        Assert.NotNull(dataClient.PageQuery);
    }

    [Theory]
    [InlineData(-90.01, 0)]
    [InlineData(90.01, 0)]
    [InlineData(0, -180.01)]
    [InlineData(0, 180.01)]
    public async Task GetPageBoundaryLocationOutside(double lat, double lng)
    {
        await GetPageThrows(new ItemQueryDto { NearLat = lat, NearLng = lng });
    }

    [Fact]
    public async Task GetPageExceptionDatesAreBackwards()
    {
        await GetPageThrows(new ItemQueryDto
        {
            DateFrom = new DateOnly(2026, 11, 3),
            DateTo = new DateOnly(2026, 11, 2)
        });
    }

    [Theory]
    [InlineData(55.86, null)]
    [InlineData(null, 9.85)]
    public async Task GetPageExceptionHalfALocation(double? lat, double? lng)
    {
        await GetPageThrows(new ItemQueryDto { NearLat = lat, NearLng = lng });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task GetPageExceptionRadiusNotPositive(double radius)
    {
        await GetPageThrows(new ItemQueryDto { NearLat = 55.86, NearLng = 9.85, RadiusKm = radius });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchUploadersZeroDoesNotAskT3(string? query)
    {
        Assert.Empty(await logic.SearchUploadersAsync(query));
        Assert.Null(dataClient.UploaderSearch);
    }

    [Fact]
    public async Task SearchUploadersOne()
    {
        dataClient.Uploaders = [new UploaderDto { Id = Owner, UserName = "victor" }];

        List<UploaderDto> result = await logic.SearchUploadersAsync(" vic ");

        Assert.Equal("victor", Assert.Single(result).UserName);
        Assert.Equal(("vic", 8), dataClient.UploaderSearch);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetByIdZeroDoesNotAskT3(int id)
    {
        Assert.Null(await logic.GetByIdAsync(id));
        Assert.Null(dataClient.LookedUpId);
    }

    [Fact]
    public async Task GetByIdOne()
    {
        dataClient.Items = [Item(1)];

        ItemDto? result = await logic.GetByIdAsync(1);

        Assert.Equal(1, result!.Id);
    }

    [Fact]
    public async Task GetByIdManyFindsTheRightOne()
    {
        dataClient.Items = [Item(1), Item(2), Item(3)];

        ItemDto? result = await logic.GetByIdAsync(2);

        Assert.Equal(2, result!.Id);
    }

    [Fact]
    public async Task CreateOneNameIsTrimmed()
    {
        CreateItemDto item = NewItem();
        item.Name = "  chair ";

        ItemDto result = await logic.CreateAsync(item);

        Assert.Equal("chair", result.Name);
        Assert.Equal("chair", dataClient.Created!.Name);
    }

    [Theory]
    [InlineData(-90, 0)]
    [InlineData(90, 0)]
    [InlineData(0, -180)]
    [InlineData(0, 180)]
    public async Task CreateBoundaryLocationInside(double lat, double lng)
    {
        CreateItemDto item = NewItem();
        item.Latitude = (decimal)lat;
        item.Longitude = (decimal)lng;

        await logic.CreateAsync(item);

        Assert.NotNull(dataClient.Created);
    }

    [Theory]
    [InlineData(-90.01, 0)]
    [InlineData(90.01, 0)]
    [InlineData(0, -180.01)]
    [InlineData(0, 180.01)]
    public async Task CreateBoundaryLocationOutside(double lat, double lng)
    {
        CreateItemDto item = NewItem();
        item.Latitude = (decimal)lat;
        item.Longitude = (decimal)lng;

        await CreateThrows(item);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateExceptionNoName(string name)
    {
        CreateItemDto item = NewItem();
        item.Name = name;

        await CreateThrows(item);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateExceptionNoCategory(int categoryId)
    {
        CreateItemDto item = NewItem();
        item.CategoryId = categoryId;

        await CreateThrows(item);
    }

    [Fact]
    public async Task CreateExceptionNoLatitude()
    {
        CreateItemDto item = NewItem();
        item.Latitude = null;

        await CreateThrows(item);
    }

    [Fact]
    public async Task CreateExceptionNoLongitude()
    {
        CreateItemDto item = NewItem();
        item.Longitude = null;

        await CreateThrows(item);
    }

    [Fact]
    public async Task CreateExceptionNotLoggedIn()
    {
        CreateItemDto item = NewItem();
        item.UploaderId = 0;

        await CreateThrows(item);
    }

    [Fact]
    public async Task UpdateZeroItemDoesNotExist()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => logic.UpdateAsync(1, ChangedItem(), Owner));
        Assert.Null(dataClient.Updated);
    }

    [Fact]
    public async Task UpdateOneByTheOwner()
    {
        dataClient.Items = [Item(1)];
        UpdateItemDto change = ChangedItem();
        change.Name = " table ";

        await logic.UpdateAsync(1, change, Owner);

        Assert.Equal(1, dataClient.Updated!.Value.Id);
        Assert.Equal("table", dataClient.Updated!.Value.Item.Name);
    }

    [Fact]
    public async Task UpdateExceptionNotTheOwner()
    {
        dataClient.Items = [Item(1)];

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => logic.UpdateAsync(1, ChangedItem(), SomeoneElse));
        Assert.Null(dataClient.Updated);
    }

    [Fact]
    public async Task UpdateExceptionNoName()
    {
        dataClient.Items = [Item(1)];
        UpdateItemDto change = ChangedItem();
        change.Name = "";

        await Assert.ThrowsAsync<ArgumentException>(() => logic.UpdateAsync(1, change, Owner));
        Assert.Null(dataClient.Updated);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task SetGoneZero(int id)
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => logic.SetGoneAsync(id, true));
        Assert.Null(dataClient.GoneCall);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SetGoneOne(bool gone)
    {
        await logic.SetGoneAsync(1, gone);

        Assert.Equal((1, gone), dataClient.GoneCall);
    }

    [Fact]
    public async Task DeleteZeroItemDoesNotExist()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => logic.DeleteAsync(1, Owner));
        Assert.Empty(dataClient.DeletedIds);
    }

    [Fact]
    public async Task DeleteOneByTheOwner()
    {
        dataClient.Items = [Item(1)];

        await logic.DeleteAsync(1, Owner);

        Assert.Equal([1], dataClient.DeletedIds);
    }

    [Fact]
    public async Task DeleteManyOnlyTheChosenOnes()
    {
        dataClient.Items = [Item(1), Item(2), Item(3)];

        await logic.DeleteAsync(1, Owner);
        await logic.DeleteAsync(3, Owner);

        Assert.Equal([1, 3], dataClient.DeletedIds);
    }

    [Fact]
    public async Task DeleteExceptionNotTheOwner()
    {
        dataClient.Items = [Item(1)];

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => logic.DeleteAsync(1, SomeoneElse));
        Assert.Empty(dataClient.DeletedIds);
    }

    private static ItemDto Item(int id, DateOnly uploaded = default) =>
        new() { Id = id, Name = "chair", UploaderId = Owner, UploadDate = uploaded };

    private static CreateItemDto NewItem() =>
        new() { Name = "chair", CategoryId = 1, Latitude = 55.86m, Longitude = 9.85m, UploaderId = Owner };

    private static UpdateItemDto ChangedItem() =>
        new() { Name = "table", CategoryId = 1, Latitude = 55.86m, Longitude = 9.85m };

    private async Task GetPageThrows(ItemQueryDto query)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => logic.GetPageAsync(query));
        Assert.Null(dataClient.PageQuery);
    }

    private async Task CreateThrows(CreateItemDto item)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => logic.CreateAsync(item));
        Assert.Null(dataClient.Created);
    }
}
