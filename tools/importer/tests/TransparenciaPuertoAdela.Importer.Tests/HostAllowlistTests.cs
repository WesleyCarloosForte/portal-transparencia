namespace TransparenciaPuertoAdela.Importer.Tests;

public class HostAllowlistTests
{
    [Theory]
    [InlineData("example.gov.py", true)]
    [InlineData("EXAMPLE.gov.py", true)]
    [InlineData("example.gov.py.", true)]
    [InlineData("www.example.gov.py", false)]
    [InlineData("sub.example.gov.py", false)]
    [InlineData("evil-example.gov.py", false)]
    [InlineData("example.gov.py.evil.com", false)]
    [InlineData("", false)]
    public void Exact_match_only(string host, bool expected) =>
        Assert.Equal(expected, new HostAllowlist(["example.gov.py"]).IsAllowed(host));

    [Theory]
    [InlineData("www.example.gov.py", true)]
    [InlineData("sub.example.gov.py", false)]
    public void Www_optional(string host, bool expected) =>
        Assert.Equal(expected, new HostAllowlist(["example.gov.py"], allowWww: true).IsAllowed(host));
}
