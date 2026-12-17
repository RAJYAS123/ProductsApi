using System.Net;
using MaxMind.GeoIP2;
using MaxMind.GeoIP2.Exceptions;
using Microsoft.Extensions.Options;
using ProductsApi.Configuration;
using ProductsApi.Models;

namespace ProductsApi.Services;

public class GeoIpLookupService : IDisposable
{
    private readonly DatabaseReader? _reader;
    private readonly ILogger<GeoIpLookupService> _logger;
    private readonly bool _enabled;

    public GeoIpLookupService(
        IOptions<GeoIpSettings> options,
        IWebHostEnvironment environment,
        ILogger<GeoIpLookupService> logger)
    {
        _logger = logger;
        var settings = options.Value;
        _enabled = settings.Enabled;

        if (!_enabled)
        {
            _logger.LogInformation("GeoIP lookup is disabled in configuration.");
            return;
        }

        var path = settings.DatabasePath;
        if (!Path.IsPathRooted(path))
        {
            path = Path.Combine(environment.ContentRootPath, path);
        }

        if (!File.Exists(path))
        {
            _logger.LogWarning(
                "GeoLite2 database not found at {DatabasePath}. Geo lookup will be skipped. " +
                "Download GeoLite2-City.mmdb from MaxMind and update GeoIp:DatabasePath in appsettings.",
                path);
            return;
        }

        try
        {
            _reader = new DatabaseReader(path);
            _logger.LogInformation("GeoLite2 database loaded from {DatabasePath}", path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open GeoLite2 database at {DatabasePath}", path);
        }
    }

    public bool IsAvailable => _enabled && _reader is not null;

    public GeoLocationInfo? Lookup(string ipAddress)
    {
        if (_reader is null || !IsPublicOrUnicastIp(ipAddress))
        {
            return null;
        }

        try
        {
            var city = _reader.City(ipAddress);
            return new GeoLocationInfo
            {
                CountryCode = city.Country.IsoCode,
                CountryName = city.Country.Name,
                Region = city.MostSpecificSubdivision.Name,
                City = city.City.Name,
                Latitude = city.Location.Latitude,
                Longitude = city.Location.Longitude,
                TimeZone = city.Location.TimeZone,
                PostalCode = city.Postal.Code
            };
        }
        catch (AddressNotFoundException)
        {
            _logger.LogDebug("No GeoIP record for {IpAddress}", ipAddress);
            return null;
        }
        catch (GeoIP2Exception ex)
        {
            _logger.LogWarning(ex, "GeoIP lookup failed for {IpAddress}", ipAddress);
            return null;
        }
    }

    private static bool IsPublicOrUnicastIp(string ipAddress)
    {
        if (!IPAddress.TryParse(ipAddress, out var ip))
        {
            return false;
        }

        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        if (IPAddress.IsLoopback(ip))
        {
            return false;
        }

        var bytes = ip.GetAddressBytes();
        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            if (bytes[0] == 10)
            {
                return false;
            }

            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            {
                return false;
            }

            if (bytes[0] == 192 && bytes[1] == 168)
            {
                return false;
            }
        }

        return true;
    }

    public void Dispose()
    {
        _reader?.Dispose();
    }
}
