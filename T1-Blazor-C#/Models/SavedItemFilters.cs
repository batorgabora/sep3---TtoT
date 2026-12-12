namespace TtoT_Blazor.Models;

// the filters the items page saves in the browser, read back by the map so both show the same items.
// the property names have to match the items page's own savedfilters class, because that's what writes them
public class SavedItemFilters
{
    public const string StorageKey = "ttot-item-filters";

    public string Search { get; set; } = "";
    public string DatePreset { get; set; } = "any";
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public int CategoryId { get; set; }
    public int? SelectedUserId { get; set; }
    public string? SelectedUserName { get; set; }
    public bool OnlyMine { get; set; }
    public bool UseLocation { get; set; }
    public double? PinLat { get; set; }
    public double? PinLng { get; set; }
    public int RadiusKm { get; set; } = 10;

    // the distance filter only counts when it's ticked and a spot was picked
    private bool DistanceOn => UseLocation && PinLat != null && PinLng != null;

    // same rules as the items page: turns the saved filters into one page of the query for t2
    public ItemQuery ToQuery(int page, int pageSize, int? currentUserId)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly? from = DatePreset switch
        {
            "today" => today,
            "week" => today.AddDays(-7),
            "month" => today.AddDays(-30),
            "year" => today.AddYears(-1),
            "custom" => DateFrom,
            _ => null
        };
        DateOnly? to = DatePreset == "custom" ? DateTo : null;

        return new ItemQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim(),
            DateFrom = from,
            DateTo = to,
            CategoryId = CategoryId == 0 ? null : CategoryId,
            UploaderId = OnlyMine ? currentUserId : SelectedUserId,
            NearLat = DistanceOn ? PinLat : null,
            NearLng = DistanceOn ? PinLng : null,
            RadiusKm = DistanceOn ? Math.Clamp(RadiusKm, 1, 100) : null,
            Sort = "newest"
        };
    }

    // short text for the map, like "books & media · last 7 days · within 10 km", or null when nothing is filtered
    public string? Describe(bool loggedIn)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(Search)) parts.Add($"\"{Search.Trim()}\"");

        string? date = DatePreset switch
        {
            "today" => "today",
            "week" => "last 7 days",
            "month" => "last 30 days",
            "year" => "last year",
            "custom" when DateFrom != null || DateTo != null => "custom dates",
            _ => null
        };
        if (date != null) parts.Add(date);

        if (CategoryId != 0) parts.Add(Categories.NameOf(CategoryId));

        if (OnlyMine && loggedIn) parts.Add("only mine");
        else if (!OnlyMine && SelectedUserId != null) parts.Add($"by {SelectedUserName ?? $"user #{SelectedUserId}"}");

        if (DistanceOn) parts.Add($"within {RadiusKm} km");

        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }
}