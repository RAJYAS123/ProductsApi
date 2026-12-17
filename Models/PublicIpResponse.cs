namespace ProductsApi.Models;

public class PublicIpResponse
{
    public string PublicIp { get; set; } = string.Empty;
    public string? RemoteIp { get; set; }
    public string? ForwardedFor { get; set; }
    public DateTime CapturedAtUtc { get; set; }
    public GeoLocationInfo? GeoLocation { get; set; }
}
