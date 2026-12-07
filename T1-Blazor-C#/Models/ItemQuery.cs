namespace TtoT_Blazor.Models;

public class ItemQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;
    public string? Search { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public int? CategoryId { get; set; }
    public int? UploaderId { get; set; }
    public double? NearLat { get; set; }
    public double? NearLng { get; set; }
    public double? RadiusKm { get; set; }
    public string Sort { get; set; } = "newest";
}
