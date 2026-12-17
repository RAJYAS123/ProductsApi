using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductsApi.Models;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class IpController : ControllerBase
{
    private readonly ClientIpResolver _clientIpResolver;
    private readonly GeoIpLookupService _geoIpLookupService;

    public IpController(ClientIpResolver clientIpResolver, GeoIpLookupService geoIpLookupService)
    {
        _clientIpResolver = clientIpResolver;
        _geoIpLookupService = geoIpLookupService;
    }

    /// <summary>Returns the caller's public IP as seen by this API.</summary>
    [HttpGet]
    public ActionResult<PublicIpResponse> GetPublicIp()
    {
        var (publicIp, remoteIp, forwardedFor) = _clientIpResolver.Resolve(HttpContext);

        return Ok(new PublicIpResponse
        {
            PublicIp = publicIp,
            RemoteIp = remoteIp,
            ForwardedFor = forwardedFor,
            CapturedAtUtc = DateTime.UtcNow,
            GeoLocation = _geoIpLookupService.Lookup(publicIp)
        });
    }

    /// <summary>Geo lookup for a specific IP using the configured GeoLite2 database.</summary>
    [HttpGet("{ipAddress}")]
    public ActionResult<GeoLocationInfo> GetGeoForIp(string ipAddress)
    {
        if (!_geoIpLookupService.IsAvailable)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "GeoIP is disabled or GeoLite2 database is not configured. Set GeoIp:DatabasePath in appsettings."
            });
        }

        var geo = _geoIpLookupService.Lookup(ipAddress);
        if (geo is null)
        {
            return NotFound(new { message = "No geo data for this IP address.", ipAddress });
        }

        return Ok(geo);
    }
}
