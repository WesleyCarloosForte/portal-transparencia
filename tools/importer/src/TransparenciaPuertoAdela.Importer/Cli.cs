using System.Net;
using TransparenciaPuertoAdela.Importer;

namespace TransparenciaPuertoAdela.Importer;

public static class Cli
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length > 0 && args[0] == "zip-inventory") return await ZipInventoryCli.RunAsync(args);
        if (args.Length > 0 && args[0] == "recover-metadata") return await RecoverMetadataCli.RunAsync(args);
        var parsed = CliParser.Parse(args);
        if (parsed.Options is not { } o)
        {
            Console.Error.WriteLine($"Error: {parsed.Error}");
            Console.Error.WriteLine("Uso: inventory --seed <url> --allow-host <host> [--allow-www] [--out <dir>] [--delay-ms 2000] [--timeout-s 15] [--max-bytes 5242880] [--user-agent \"...\"] [--dry-run]");
            return 2;
        }
        var allow = new HostAllowlist(o.AllowHosts, o.AllowWww);
        var guard = new SsrfGuard(new SystemDnsResolver());
        using var handler = PinnedConnectCallback.CreateHandler(guard);
        using var http = new HttpClient(handler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
        var settings = new FetcherSettings(TimeSpan.FromMilliseconds(o.DelayMs), TimeSpan.FromSeconds(o.TimeoutS), o.MaxBytes, o.UserAgent);
        var fetcher = new SafeFetcher(http, guard, allow, new TaskDelayProvider(), settings);
        try
        {
            var result = await new InventoryRunner(o, fetcher).RunAsync(CancellationToken.None);
            if (!o.DryRun) ManifestWriter.WriteAll(o.OutDir, result);
            Console.WriteLine($"Enlaces: {result.TotalLinks} | Documentos: {result.Documents} | Duplicados: {result.Duplicates} | Errores: {result.Errors}");
            Console.WriteLine(o.DryRun ? "Dry-run: no se escribieron archivos." : $"Manifiesto escrito en: {Path.GetFullPath(o.OutDir)}");
            if (result.StoppedReason is not null) { Console.Error.WriteLine($"DETENIDO: {result.StoppedReason}"); return 3; }
            return 0;
        }
        catch (InventoryAbortException ex)
        {
            Console.Error.WriteLine($"DETENIDO [{ex.Code}]: {ex.Message}");
            if (!o.DryRun && fetcher.Log.Count > 0)
            {
                try
                {
                    ManifestWriter.WriteRequestLog(o.OutDir, fetcher.Log);
                    Console.Error.WriteLine($"Registro de peticiones escrito en: {Path.GetFullPath(o.OutDir)}");
                }
                catch (IOException ioe) { Console.Error.WriteLine($"No se pudo escribir requests.jsonl: {ioe.Message}"); }
            }
            return 1;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Error de E/S: {ex.Message}");
            return 1;
        }
    }
}
