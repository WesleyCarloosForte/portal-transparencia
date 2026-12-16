namespace TransparenciaPuertoAdela.Importer.Tests;

public class HtmlLinkExtractorTests
{
    [Fact]
    public void Extracts_href_text_and_nearest_heading()
    {
        var html = """
            <html><body><h1>Portal</h1>
            <!-- <a href="/comentado.pdf">no</a> -->
            <script>var x = '<a href="/script.pdf">x</a>';</script>
            <h2>Nómina   2024 &amp; más</h2>
            <p><a class="x" href='/docs/a.pdf'>  Enero
               <b>2024</b> </a></p>
            <h3>Otra sección</h3>
            <a href=/docs/b.xlsx>b</a><a href="">vacio</a><a name="ancla">sin href</a>
            </body></html>
            """;
        var links = HtmlLinkExtractor.Extract(html);
        Assert.Equal(2, links.Count);
        Assert.Equal(new ExtractedLink("/docs/a.pdf", "Enero 2024", "Nómina 2024 & más"), links[0]);
        Assert.Equal(new ExtractedLink("/docs/b.xlsx", "b", "Otra sección"), links[1]);
    }

    [Fact]
    public void Decodes_entities_in_href_and_handles_gt_in_attribute()
    {
        var links = HtmlLinkExtractor.Extract("<a title=\"a>b\" href=\"/d?a=1&amp;b=2\">t</a>");
        Assert.Single(links);
        Assert.Equal("/d?a=1&b=2", links[0].Href);
        Assert.Null(links[0].Context);
    }

    [Fact]
    public void Unterminated_markup_does_not_throw() =>
        Assert.Empty(HtmlLinkExtractor.Extract("<a href=\"/x.pdf"));

    [Fact]
    public void Anchor_without_text_has_null_text() =>
        Assert.Null(HtmlLinkExtractor.Extract("<a href='/x.pdf'></a>")[0].Text);
}
