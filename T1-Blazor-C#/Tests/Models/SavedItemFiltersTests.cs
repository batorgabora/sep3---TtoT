using TtoT_Blazor.Models;

namespace TtoT_Blazor.Tests.Models;

public class SavedItemFiltersTests
{
    private readonly SavedItemFilters filters = new();

    [Fact]
    public void ToQueryZero()
    {
        ItemQuery query = filters.ToQuery(1, 15, 7);

        Assert.Null(query.Search);
        Assert.Null(query.CategoryId);
        Assert.Null(query.UploaderId);
        Assert.Null(query.RadiusKm);
    }

    [Fact]
    public void ToQueryMany()
    {
        filters.Search = " chair ";
        filters.CategoryId = 3;
        filters.OnlyMine = true;

        ItemQuery query = filters.ToQuery(1, 15, 7);

        Assert.Equal("chair", query.Search);
        Assert.Equal(3, query.CategoryId);
        Assert.Equal(7, query.UploaderId);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(100, 100)]
    [InlineData(101, 100)]
    public void ToQueryBoundaryRadius(int saved, double used)
    {
        filters.UseLocation = true;
        filters.PinLat = 55.86;
        filters.PinLng = 9.85;
        filters.RadiusKm = saved;

        Assert.Equal(used, filters.ToQuery(1, 15, 7).RadiusKm);
    }

    [Fact]
    public void DescribeZero()
    {
        Assert.Null(filters.Describe(true));
    }

    [Fact]
    public void DescribeMany()
    {
        filters.DatePreset = "week";
        filters.CategoryId = 1;

        Assert.Equal("last 7 days · furniture", filters.Describe(true));
    }
}
