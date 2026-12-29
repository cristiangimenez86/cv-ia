using System.Net;
using System.Net.Sockets;

namespace CvIa.Api;

/// <summary>Identifies a visitor for daily voice and contact limits. The value is kept in memory only and must not be logged.</summary>
internal static class VisitorAddress
{
    /// <summary>
    /// Set by the web server from the address that Nginx resolved. Browsers cannot set it: the web server builds
    /// the request headers itself, and the API requires its bearer token in production.
    /// </summary>
    internal const string Header = "X-Visitor-Address";

    private const int Ipv6NetworkBytes = 8;

    /// <summary>Without a valid header the caller is the web server, so those visitors share one limit.</summary>
    internal static string Resolve(HttpContext context)
    {
        var address = IPAddress.TryParse(context.Request.Headers[Header].ToString(), out var forwarded)
            ? forwarded
            : context.Connection.RemoteIpAddress;
        return address is null ? "unknown" : Normalize(address);
    }

    /// <summary>One IPv6 connection owns a whole /64, so the rest of the address does not identify a visitor.</summary>
    internal static string Normalize(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, Ipv6NetworkBytes, bytes.Length - Ipv6NetworkBytes);
        return new IPAddress(bytes).ToString();
    }
}
