namespace TransparenciaPuertoAdela.Importer.Tests;

public sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    public List<(string Method, string Url)> Requests { get; } = [];
    public int MaxConcurrent { get; private set; }
    private int _current;

    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> sync)
        : this((r, _) => Task.FromResult(sync(r))) { }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var c = Interlocked.Increment(ref _current);
        MaxConcurrent = Math.Max(MaxConcurrent, c);
        Requests.Add((request.Method.Method, request.RequestUri!.AbsoluteUri));
        try { return await respond(request, ct); }
        finally { Interlocked.Decrement(ref _current); }
    }
}
