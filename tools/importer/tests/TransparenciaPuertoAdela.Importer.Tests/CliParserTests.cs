namespace TransparenciaPuertoAdela.Importer.Tests;

public class CliParserTests
{
    [Fact]
    public void Defaults_applied()
    {
        var r = CliParser.Parse(["inventory", "--seed", "https://example.gov.py/p/", "--allow-host", "example.gov.py"]);
        Assert.Null(r.Error);
        Assert.Equal(2000, r.Options!.DelayMs);
        Assert.Equal(15, r.Options.TimeoutS);
        Assert.Equal(5242880, r.Options.MaxBytes);
        Assert.False(r.Options.DryRun);
        Assert.Contains("PENDIENTE", r.Options.UserAgent);
    }

    [Theory]
    [InlineData("--seed", "ftp://example.gov.py/")]
    [InlineData("--seed", "no-es-url")]
    public void Rejects_bad_seed(string flag, string value) =>
        Assert.NotNull(CliParser.Parse(["inventory", flag, value, "--allow-host", "example.gov.py"]).Error);

    [Fact]
    public void Rejects_seed_host_not_in_allowlist() =>
        Assert.NotNull(CliParser.Parse(["inventory", "--seed", "https://otro.com/", "--allow-host", "example.gov.py"]).Error);

    [Fact]
    public void Rejects_delay_below_two_seconds() =>
        Assert.NotNull(CliParser.Parse(["inventory", "--seed", "https://example.gov.py/", "--allow-host", "example.gov.py", "--delay-ms", "500"]).Error);

    [Fact]
    public void Requires_command_and_allow_host()
    {
        Assert.NotNull(CliParser.Parse([]).Error);
        Assert.NotNull(CliParser.Parse(["inventory", "--seed", "https://example.gov.py/"]).Error);
    }
}
