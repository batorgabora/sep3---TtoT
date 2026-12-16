using TtoT_Blazor.Models;

namespace TtoT_Blazor.Tests.Models;

public class SavedItemFiltersTests
{
    private const int Me = 7;

    private readonly SavedItemFilters filters = new();

    [Fact]
    public void ToQueryZeroNothingIsFiltered()
    {
        ItemQuery query = filters.ToQuery(1, 15, Me);

        Assert.Equal(1, query.Page);
        Assert.Equal(15, query.PageSize);
        Assert.Null(query.Search);
        Assert.Null(query.DateFrom);
        Assert.Null(query.DateTo);
        Assert.Null(query.CategoryId);
        Assert.Null(query.UploaderId);
        Assert.Null(query.NearLat);
        Assert.Null(query.NearLng);
        Assert.Null(query.RadiusKm);
    }

    [Fact]
    public void ToQueryOneSearchIsTrimmed()
    {
        filters.Search = " chair ";

        Assert.Equal("chair", filters.ToQuery(1, 15, Me).Search);
    }

    [Fact]
    public void ToQueryManyFiltersAtOnce()
    {
        filters.Search = "chair";
        filters.CategoryId = 3;
        filters.SelectedUserId = 8;
        filters.UseLocation = true;
        filters.PinLat = 55.86;
        filters.PinLng = 9.85;
        filters.DatePreset = "custom";
        filters.DateFrom = new DateOnly(2026, 11, 1);
        filters.DateTo = new DateOnly(2026, 11, 30);

        ItemQuery query = filters.ToQuery(2, 50, Me);

        Assert.Equal("chair", query.Search);
        Assert.Equal(3, query.CategoryId);
        Assert.Equal(8, query.UploaderId);
        Assert.Equal(55.86, query.NearLat);
        Assert.Equal(9.85, query.NearLng);
        Assert.Equal(10, query.RadiusKm);
        Assert.Equal(new DateOnly(2026, 11, 1), query.DateFrom);
        Assert.Equal(new DateOnly(2026, 11, 30), query.DateTo);
    }

    [Theory]
    [InlineData("today", 0)]
    [InlineData("week", 7)]
    [InlineData("month", 30)]
    public void ToQueryManyDatePresets(string preset, int daysBack)
    {
        filters.DatePreset = preset;

        ItemQuery query = filters.ToQuery(1, 15, Me);

        Assert.Equal(DateOnly.FromDateTime(DateTime.Today).AddDays(-daysBack), query.DateFrom);
        Assert.Null(query.DateTo);
    }

    [Fact]
    public void ToQueryManyDatePresetYear()
    {
        filters.DatePreset = "year";

        Assert.Equal(DateOnly.FromDateTime(DateTime.Today).AddYears(-1), filters.ToQuery(1, 15, Me).DateFrom);
    }

    [Fact]
    public void ToQueryManyOnlyMineWinsOverSelectedUser()
    {
        filters.OnlyMine = true;
        filters.SelectedUserId = 8;

        Assert.Equal(Me, filters.ToQuery(1, 15, Me).UploaderId);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(100, 100)]
    [InlineData(101, 100)]
    public void ToQueryBoundaryRadius(int saved, double used)
    {
        filters.UseLocation = true;
        filters.PinLat = 55.86;
        filters.PinLng = 9.85;
        filters.RadiusKm = saved;

        Assert.Equal(used, filters.ToQuery(1, 15, Me).RadiusKm);
    }

    [Theory]
    [InlineData(false, 55.86, 9.85)]
    [InlineData(true, null, 9.85)]
    [InlineData(true, 55.86, null)]
    public void ToQueryBoundaryDistanceNeedsTheTickAndAPin(bool ticked, double? lat, double? lng)
    {
        filters.UseLocation = ticked;
        filters.PinLat = lat;
        filters.PinLng = lng;

        ItemQuery query = filters.ToQuery(1, 15, Me);

        Assert.Null(query.NearLat);
        Assert.Null(query.NearLng);
        Assert.Null(query.RadiusKm);
    }

    [Fact]
    public void DescribeZero()
    {
        Assert.Null(filters.Describe(loggedIn: true));
    }

    [Fact]
    public void DescribeOne()
    {
        filters.CategoryId = 3;

        Assert.Equal("books & media", filters.Describe(loggedIn: true));
    }

    [Fact]
    public void DescribeMany()
    {
        filters.Search = "chair";
        filters.DatePreset = "week";
        filters.CategoryId = 1;
        filters.SelectedUserId = 8;
        filters.SelectedUserName = "bator";
        filters.UseLocation = true;
        filters.PinLat = 55.86;
        filters.PinLng = 9.85;

        Assert.Equal("\"chair\" · last 7 days · furniture · by bator · within 10 km", filters.Describe(loggedIn: true));
    }

    [Theory]
    [InlineData(true, "only mine")]
    [InlineData(false, null)]
    public void DescribeBoundaryOnlyMineNeedsALogin(bool loggedIn, string? expected)
    {
        filters.OnlyMine = true;

        Assert.Equal(expected, filters.Describe(loggedIn));
    }

    [Fact]
    public void DescribeBoundaryUserWithoutAName()
    {
        filters.SelectedUserId = 8;

        Assert.Equal("by user #8", filters.Describe(loggedIn: true));
    }
}
