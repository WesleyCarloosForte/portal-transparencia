using System.Net;
using System.Net.Sockets;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Valida la IP efectivamente conectada (evita DNS rebinding entre validación y conexión).</summary>
public sealed class PinnedConnectCallback(SsrfGuard guard)
{
    public async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext ctx, CancellationToken ct)
    {
        var host = ctx.DnsEndPoint.Host;
        var ips = IPAddress.TryParse(host, out var lit)
            ? [lit]
            : await guard.ResolveAndValidateAsync(host, ct);
        foreach (var ip in ips) guard.ValidateLiteral(ip);
        Exception? last = null;
        foreach (var ip in ips)
        {
            var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(ip, ctx.DnsEndPoint.Port), ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception ex) when (ex is SocketException)
            {
                socket.Dispose();
                last = ex;
            }
            catch { socket.Dispose(); throw; }
        }
        throw new IOException($"No se pudo conectar a ninguna IP validada de {host}", last);
    }

    /// <summary>
    /// Handler con la conexión anclada a IP validadas (sin proxy, sin cookies, sin redirección automática).
    /// Para pruebas: pasar un <see cref="SsrfGuard"/> con allowLoopbackForTests=true; el CLI nunca lo habilita.
    /// </summary>
    public static SocketsHttpHandler CreateHandler(SsrfGuard guard) => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate | System.Net.DecompressionMethods.Brotli,
        ConnectCallback = new PinnedConnectCallback(guard).ConnectAsync,
    };
}
