using System.Net;
using System.Net.Sockets;

namespace Cherub.Tools.Http;

/// <summary>
/// Validates a URL before it is dialled. The agent chooses these URLs, so treat every
/// one as untrusted: enforce the scheme, the host allow-list, and — unless explicitly
/// permitted — refuse anything resolving into the local network.
/// </summary>
public static class UrlGuard
{
    public static Uri Parse(string url, HttpFetchOptions options)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new HttpFetchException($"'{url}' is not an absolute URL.");
        }

        return Check(uri, options);
    }

    public static Uri Check(Uri uri, HttpFetchOptions options)
    {
        if (!options.AllowedSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase))
        {
            throw new HttpFetchException(
                $"Scheme '{uri.Scheme}' is not allowed (allowed: {string.Join(", ", options.AllowedSchemes)}).");
        }

        if (options.AllowedHosts.Count > 0 &&
            !options.AllowedHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
        {
            throw new HttpFetchException($"Host '{uri.Host}' is not in the allow-list.");
        }

        return uri;
    }

    /// <summary>Resolves the host and rejects private targets. Call after <see cref="Check"/>.</summary>
    public static async Task EnsureRoutableAsync(
        Uri uri,
        HttpFetchOptions options,
        CancellationToken cancellationToken = default)
    {
        if (options.AllowPrivateNetwork)
        {
            return;
        }

        IPAddress[] addresses;
        if (IPAddress.TryParse(uri.Host, out var literal))
        {
            addresses = [literal];
        }
        else
        {
            try
            {
                addresses = await Dns.GetHostAddressesAsync(uri.Host, cancellationToken);
            }
            catch (SocketException ex)
            {
                throw new HttpFetchException($"Could not resolve host '{uri.Host}'.", ex);
            }
        }

        if (addresses.Length == 0)
        {
            throw new HttpFetchException($"Host '{uri.Host}' resolved to no addresses.");
        }

        foreach (var address in addresses)
        {
            if (IsPrivate(address))
            {
                throw new HttpFetchException(
                    $"Host '{uri.Host}' resolves to the private address {address}. " +
                    "Set AllowPrivateNetwork to permit this.");
            }
        }
    }

    public static bool IsPrivate(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6LinkLocal
                || address.IsIPv6SiteLocal
                || address.IsIPv6UniqueLocal
                || address.Equals(IPAddress.IPv6Any);
        }

        var octets = address.GetAddressBytes();
        return octets[0] switch
        {
            0 or 10 or 127 => true,
            169 when octets[1] == 254 => true,  // link-local, incl. cloud metadata
            172 when octets[1] is >= 16 and <= 31 => true,
            192 when octets[1] == 168 => true,
            100 when octets[1] is >= 64 and <= 127 => true,  // carrier-grade NAT
            >= 224 => true,  // multicast and reserved
            _ => false,
        };
    }
}
