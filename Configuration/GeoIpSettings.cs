namespace ProductsApi.Configuration;

public class GeoIpSettings
{
    public const string SectionName = "GeoIp";

    /// <summary>Path to GeoLite2 .mmdb file (absolute or relative to content root).</summary>
    public string DatabasePath { get; set; } = "GeoData/GeoLite2-City.mmdb";

    public bool Enabled { get; set; } = true;

    /// <summary>Optional: MaxMind account ID (for geoipupdate / documentation; not used at lookup time).</summary>
    public string? AccountId { get; set; }

    /// <summary>Optional: MaxMind license key (for geoipupdate; do not commit real keys).</summary>
    public string? LicenseKey { get; set; }
}
