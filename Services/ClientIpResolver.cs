using System.Net;

namespace ProductsApi.Services;

public class ClientIpResolver
{
    public (string PublicIp, string? RemoteIp, string? ForwardedFor) Resolve(HttpContext context)
    {
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            var clientIp = forwardedFor.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();
            if (IsValidIp(clientIp))
            {
                return (NormalizeIp(clientIp)!, FormatRemoteIp(context.Connection.RemoteIpAddress), forwardedFor);
            }
        }

        var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (IsValidIp(realIp))
        {
            return (NormalizeIp(realIp)!, FormatRemoteIp(context.Connection.RemoteIpAddress), forwardedFor);
        }

        var remote = context.Connection.RemoteIpAddress;
        var remoteText = FormatRemoteIp(remote) ?? "unknown";
        var publicIp = remote is null ? "unknown" : NormalizeIp(remote.ToString()) ?? remoteText;

        return (publicIp, remoteText, forwardedFor);
    }

    private static bool IsValidIp(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) && IPAddress.TryParse(value, out _);
    }

    private static string? FormatRemoteIp(IPAddress? address)
    {
        if (address is null)
        {
            return null;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4().ToString();
        }

        return address.ToString();
    }

    private static string? NormalizeIp(string? value)
    {
        if (!IPAddress.TryParse(value, out var address))
        {
            return value;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4().ToString();
        }

        return address.ToString();
    }
}
