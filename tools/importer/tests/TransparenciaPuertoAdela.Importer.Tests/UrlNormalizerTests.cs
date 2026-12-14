namespace TransparenciaPuertoAdela.Importer.Tests;

public class UrlNormalizerTests
{
    [Theory]
    [InlineData("HTTPS://Example.GOV.py/a/b.pdf#page=2", "https://example.gov.py/a/b.pdf")]
    [InlineData("https://example.gov.py:443/a.pdf", "https://example.gov.py/a.pdf")]
    [InlineData("http://example.gov.py:80/a.pdf?x=1#f", "http://example.gov.py/a.pdf?x=1")]
    [InlineData("https://example.gov.py/a/../b.pdf", "https://example.gov.py/b.pdf")]
    public void Normalizes(string input, string expected) =>
        Assert.Equal(expected, UrlNormalizer.Normalize(new Uri(input)));
}
