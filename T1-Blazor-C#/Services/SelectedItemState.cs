namespace TtoT_Blazor.Services;

// remembers which item page is open, so the nav menu can show it under "items"
public class SelectedItemState
{
    public int? ItemId { get; private set; }
    public string? ItemName { get; private set; }

    public event Action? Changed;

    public void Set(int itemId, string itemName)
    {
        if (ItemId == itemId && ItemName == itemName)
        {
            return;
        }

        ItemId = itemId;
        ItemName = itemName;
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (ItemId == null)
        {
            return;
        }

        ItemId = null;
        ItemName = null;
        Changed?.Invoke();
    }
}