using TtoT_Blazor.Models;

namespace TtoT_Blazor.Tests.Models;

public class CategoriesTests
{
    [Theory]
    [InlineData(0, "category 0")]
    [InlineData(1, "furniture")]
    [InlineData(10, "other")]
    [InlineData(11, "category 11")]
    public void NameOfBoundary(int id, string name)
    {
        Assert.Equal(name, Categories.NameOf(id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void PictureOfBoundaryUnknownCategoryHasNoPicture(int id)
    {
        Assert.Null(Categories.PictureOf(id));
    }

    [Fact]
    public void PictureOfManyEveryCategoryHasAPicture()
    {
        Assert.All(Categories.All.Keys, id => Assert.NotNull(Categories.PictureOf(id)));
    }
}
