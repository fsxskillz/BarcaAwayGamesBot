using System.Net;
using System.Text;
using BarcaAwayTickets.Scraping;
using Xunit;

namespace BarcaAwayTickets.Tests;

public sealed class BarcaScraperTests
{
    [Fact]
    public async Task ScrapeAsync_ParsesTicketLinksAndClosingForm()
    {
        const string html = """
            <h2><strong>AVAILABLE MATCHES</strong></h2>
            <h2><strong>VALENCIA - FC BARCELONA*</strong></h2>
            <p>Closing form: 25 August, 11.59 PM</p>
            <div><a class="button button--primary" href="/webapp/en/desplacaments/213/">VALENCIA - FC BARCELONA TICKETS</a></div>
            <h2><strong>SEVILLA - FC BARCELONA</strong></h2>
            <p>Date: 12 September 2026</p>
            <div><a class="button" href="https://tickets.example.test/214">SEVILLA TICKETS</a></div>
            <p>*The match schedule is subject to possible changes</p>
            <p><a class="button" href="https://should-not-be-read.example">Unrelated tickets</a></p>
            """;
        using var client = new HttpClient(new StubHandler(html));
        var matches = await new BarcaScraper(client).ScrapeAsync();

        Assert.Collection(matches,
            first =>
            {
                Assert.Equal("VALENCIA - FC BARCELONA", first.Name);
                Assert.Null(first.Date);
                Assert.Equal("25 August, 11.59 PM", first.ClosingForm);
                Assert.Equal("https://www.fcbarcelona.com/webapp/en/desplacaments/213/", first.Id);
            },
            second =>
            {
                Assert.Equal("SEVILLA - FC BARCELONA", second.Name);
                Assert.Equal("Date: 12 September 2026", second.Date);
                Assert.Equal("https://tickets.example.test/214", second.Id);
            });
    }

    [Fact]
    public async Task ScrapeAsync_ThrowsWhenAvailableMatchesMarkerIsMissing()
    {
        using var client = new HttpClient(new StubHandler("<p>Temporarily unavailable</p>"));
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => new BarcaScraper(client).ScrapeAsync());
        Assert.Contains("AVAILABLE MATCHES", exception.Message);
    }

    [Fact]
    public async Task ScrapeAsync_AlsoAcceptsParagraphMarker()
    {
        const string html = """
            <p>AVAILABLE MATCHES</p>
            <p><strong>ATHLETIC CLUB - FC BARCELONA</strong></p>
            <p>Closing form: 30 September, 23.59 PM</p>
            <div><a href="https://taquilla.fcbarcelona.cat/webapp/en/desplacaments/217/">ATHLETIC CLUB TICKETS</a></div>
            <p>No changes, returns and/or cancellations are possible once the purchase is complete.</p>
            """;
        using var client = new HttpClient(new StubHandler(html));

        var match = Assert.Single(await new BarcaScraper(client).ScrapeAsync());

        Assert.Equal("ATHLETIC CLUB - FC BARCELONA", match.Name);
        Assert.Equal("30 September, 23.59 PM", match.ClosingForm);
    }

    private sealed class StubHandler(string html) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(html, Encoding.UTF8, "text/html") });
    }
}
