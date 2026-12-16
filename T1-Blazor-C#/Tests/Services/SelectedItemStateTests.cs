using TtoT_Blazor.Services;

namespace TtoT_Blazor.Tests.Services;

public class SelectedItemStateTests
{
    private readonly SelectedItemState state = new();
    private int changes;

    public SelectedItemStateTests()
    {
        state.Changed += () => changes++;
    }

    [Fact]
    public void NewStateZero()
    {
        Assert.Null(state.ItemId);
        Assert.Null(state.ItemName);
    }

    [Fact]
    public void SetOne()
    {
        state.Set(1, "chair");

        Assert.Equal(1, state.ItemId);
        Assert.Equal("chair", state.ItemName);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void SetManyLastOneWins()
    {
        state.Set(1, "chair");
        state.Set(2, "lamp");

        Assert.Equal(2, state.ItemId);
        Assert.Equal("lamp", state.ItemName);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void SetBoundarySameItemTwiceChangesOnce()
    {
        state.Set(1, "chair");
        state.Set(1, "chair");

        Assert.Equal(1, changes);
    }

    [Fact]
    public void SetBoundarySameItemNewName()
    {
        state.Set(1, "chair");
        state.Set(1, "red chair");

        Assert.Equal("red chair", state.ItemName);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void ClearZeroNothingToClear()
    {
        state.Clear();

        Assert.Equal(0, changes);
    }

    [Fact]
    public void ClearOne()
    {
        state.Set(1, "chair");

        state.Clear();

        Assert.Null(state.ItemId);
        Assert.Null(state.ItemName);
        Assert.Equal(2, changes);
    }
}
