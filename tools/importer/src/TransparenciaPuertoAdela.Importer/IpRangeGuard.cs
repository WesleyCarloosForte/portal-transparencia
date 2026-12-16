using System.Net;
using System.Net.Sockets;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Decide si una IP pertenece a un rango no permitido (anti-SSRF).</summary>
public static class IpRangeGuard
{
    public static bool IsBlocked(IPAddress ip, bool allowLoopback = false)
    {
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv4MappedToIPv6) return IsBlocked(ip.MapToIPv4(), allowLoopback);
            var b = ip.GetAddressBytes();
            // NAT64 64:ff9b::/96 embebe una IPv4
            if (b[0] == 0 && b[1] == 0x64 && b[2] == 0xff && b[3] == 0x9b && b[4..12].All(x => x == 0))
                return IsBlocked(new IPAddress(b[12..16]), allowLoopback);
            // 2002::/16 (6to4): IPv4 embebida en bytes 2-5
            if (b[0] == 0x20 && b[1] == 0x02) return IsBlocked(new IPAddress(b[2..6]), allowLoopback);
            // ::/96 IPv4-compatible (excepto :: y ::1, tratados abajo)
            if (b[..12].All(x => x == 0) && !IPAddress.IPv6Any.Equals(ip) && !IPAddress.IPv6Loopback.Equals(ip)) return true;
            // 64:ff9b:1::/48 NAT64 local
            if (b[0] == 0 && b[1] == 0x64 && b[2] == 0xff && b[3] == 0x9b && b[4] == 0 && b[5] == 1) return true;
            // 2001::/32 Teredo, 2001:db8::/32 documentación
            if (b[0] == 0x20 && b[1] == 0x01 && ((b[2] == 0 && b[3] == 0) || (b[2] == 0x0d && b[3] == 0xb8))) return true;
            // 100::/64 descarte
            if (b[0] == 0x01 && b[1] == 0 && b[2..8].All(x => x == 0)) return true;
            // ::ffff:0:0/96 (SIIT/mapeada no canónica ya cubierta arriba), 2001:10::/28, 2001:20::/28, 3fff::/20, 5f00::/16
            if (b[..8].All(x => x == 0) && b[8] == 0xff && b[9] == 0xff && b[10] == 0 && b[11] == 0) return true; // ::ffff:0:0/96 SIIT (bloqueado; IPv4 incrustada tambien evaluada)
            if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0 && (b[3] & 0xF0) is 0x10 or 0x20) return true;
            if (b[0] == 0x3f && b[1] == 0xff && (b[2] & 0xF0) == 0) return true;
            if (b[0] == 0x5f && b[1] == 0x00) return true;
            if (IPAddress.IPv6Loopback.Equals(ip)) return !allowLoopback;
            if (IPAddress.IPv6None.Equals(ip) || IPAddress.IPv6Any.Equals(ip)) return true;
            if (ip.IsIPv6Multicast || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) return true;
            if ((b[0] & 0xFE) == 0xFC) return true; // fc00::/7
            return false;
        }
        if (ip.AddressFamily != AddressFamily.InterNetwork) return true;

        var v = ip.GetAddressBytes();
        if (v[0] == 127) return !allowLoopback;
        if (v[0] == 0) return true;
        if (v[0] == 10) return true;
        if (v[0] == 100 && (v[1] & 0xC0) == 64) return true;           // 100.64/10
        if (v[0] == 169 && v[1] == 254) return true;
        if (v[0] == 172 && (v[1] & 0xF0) == 16) return true;
        if (v[0] == 192 && v[1] == 168) return true;
        if (v[0] == 192 && v[1] == 88 && v[2] == 99) return true;      // 192.88.99/24 6to4 relay
        if (v[0] == 192 && v[1] == 0 && (v[2] == 0 || v[2] == 2)) return true;
        if (v[0] == 198 && (v[1] & 0xFE) == 18) return true;           // 198.18/15
        if (v[0] == 198 && v[1] == 51 && v[2] == 100) return true;
        if (v[0] == 203 && v[1] == 0 && v[2] == 113) return true;
        if (v[0] >= 224) return true;                                  // multicast, reservado, broadcast
        return false;
    }
}
