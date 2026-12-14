using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace TransparenciaPuertoAdela.Importer.Tests;

/// <summary>Servidor TLS local (loopback, certificado autofirmado) que responde siempre la misma respuesta HTTP/1.1 con Connection: close.</summary>
public sealed class LocalTlsServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly X509Certificate2 _cert;
    private readonly byte[] _head;
    private readonly byte[] _body;
    private readonly CancellationTokenSource _cts = new();
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public LocalTlsServer(string extraHeaders, byte[] body)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var tmp = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _cert = X509CertificateLoader.LoadPkcs12(tmp.Export(X509ContentType.Pfx), null);
        _head = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/pdf\r\n" + extraHeaders + "Connection: close\r\n\r\n");
        _body = body;
        _listener.Start();
        _ = Task.Run(AcceptLoop);
    }

    private async Task AcceptLoop()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                var c = await _listener.AcceptTcpClientAsync(_cts.Token);
                _ = Task.Run(() => Handle(c));
            }
        }
        catch { /* cierre */ }
    }

    private async Task Handle(TcpClient c)
    {
        try
        {
            using var _ = c;
            using var ssl = new SslStream(c.GetStream(), false);
            await ssl.AuthenticateAsServerAsync(_cert);
            var buf = new byte[4096];
            var acc = new StringBuilder();
            while (!acc.ToString().Contains("\r\n\r\n"))
            {
                var n = await ssl.ReadAsync(buf);
                if (n == 0) return;
                acc.Append(Encoding.ASCII.GetString(buf, 0, n));
            }
            await ssl.WriteAsync(_head);
            await ssl.WriteAsync(_body);
            await ssl.FlushAsync();
        }
        catch { /* el cliente puede cortar */ }
    }

    /// <summary>Handler que ignora el host/puerto pedido y conecta a este servidor, con descompresión automática gzip.</summary>
    public SocketsHttpHandler CreateClientHandler() => new()
    {
        UseProxy = false,
        AutomaticDecompression = DecompressionMethods.GZip,
        ConnectCallback = async (_, ct) =>
        {
            var tcp = new TcpClient();
            await tcp.ConnectAsync(IPAddress.Loopback, Port, ct);
            return tcp.GetStream();
        },
        SslOptions = new SslClientAuthenticationOptions { RemoteCertificateValidationCallback = (_, _, _, _) => true },
    };

    public void Dispose()
    {
        _cts.Cancel();
        _listener.Stop();
        _cert.Dispose();
    }
}
