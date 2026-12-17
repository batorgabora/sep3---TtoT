using TtoT_Blazor.Services;

namespace TtoT_Blazor.Tests.Services;

public class SelectedItemStateTests
{
    private readonly SelectedItemState state = new();

    [Fact]
    public void SetOne()
    {
        state.Set(1, "chair");

        Assert.Equal(1, state.ItemId);
        Assert.Equal("chair", state.ItemName);
    }

    [Fact]
    public void SetMany()
    {
        state.Set(1, "chair");
        state.Set(2, "lamp");

        Assert.Equal("lamp", state.ItemName);
    }

    [Fact]
    public void SetBoundarySameItemTwice()
    {
        int changes = 0;
        state.Changed += () => changes++;

        state.Set(1, "chair");
        state.Set(1, "chair");

        Assert.Equal(1, changes);
    }

    [Fact]
    public void ClearOne()
    {
        state.Set(1, "chair");

        state.Clear();

        Assert.Null(state.ItemId);
    }
}
