namespace TransparenciaPuertoAdela.Importer.Tests;

public class RobotsPolicyTests
{
    private const string UA = "TransparenciaPuertoAdela-Inventario/0.1 (+contacto: PENDIENTE)";

    [Fact]
    public void Disallow_all_for_wildcard()
    {
        var r = RobotsPolicy.Parse("User-agent: *\nDisallow: /\n");
        Assert.False(r.IsAllowed(UA, "/x"));
    }

    [Fact]
    public void Empty_disallow_allows_everything() =>
        Assert.True(RobotsPolicy.Parse("User-agent: *\nDisallow:\n").IsAllowed(UA, "/x"));

    [Fact]
    public void Longest_match_and_allow_override()
    {
        var r = RobotsPolicy.Parse("User-agent: *\nDisallow: /privado/\nAllow: /privado/publico/\n");
        Assert.False(r.IsAllowed(UA, "/privado/a.pdf"));
        Assert.True(r.IsAllowed(UA, "/privado/publico/a.pdf"));
        Assert.True(r.IsAllowed(UA, "/otro"));
    }

    [Fact]
    public void Specific_group_beats_wildcard()
    {
        var r = RobotsPolicy.Parse("User-agent: *\nDisallow:\n\nUser-agent: TransparenciaPuertoAdela-Inventario\nDisallow: /fonacide\n");
        Assert.False(r.IsAllowed(UA, "/fonacide-2024/"));
        Assert.True(r.IsAllowed("Otro/1.0", "/fonacide-2024/"));
    }

    [Fact]
    public void Wildcards_and_end_anchor()
    {
        var r = RobotsPolicy.Parse("User-agent: *\nDisallow: /*.pdf$\n");
        Assert.False(r.IsAllowed(UA, "/a/b.pdf"));
        Assert.True(r.IsAllowed(UA, "/a/b.pdf?x=1"));
    }

    [Fact]
    public void Crawl_delay_parsed() =>
        Assert.Equal(TimeSpan.FromSeconds(5), RobotsPolicy.Parse("User-agent: *\nCrawl-delay: 5\n").GetCrawlDelay(UA));

    [Fact]
    public void No_groups_means_allowed() => Assert.True(RobotsPolicy.Parse("").IsAllowed(UA, "/x"));
}
