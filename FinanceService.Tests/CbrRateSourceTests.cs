using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FinanceService.Infrastructure;

namespace FinanceService.Tests;

public sealed class CbrRateSourceTests
{
    [Fact]
    public async Task FetchRatesAsync_usesEndpointAndDecodesDeclaredCharset()
    {
        const string xml = """
            <ValCurs>
              <Valute ID="R01235"><CharCode>USD</CharCode><Name>Доллар США</Name><Nominal>1</Nominal><Value>91,00</Value></Valute>
            </ValCurs>
            """;
        var handler = new StubHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(Encoding.GetEncoding("windows-1251").GetBytes(xml))
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/xml") { CharSet = "windows-1251" };
            return response;
        });
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://cbr.example/") };
        var source = new CbrRateSource(client);

        var rates = await source.FetchRatesAsync(CancellationToken.None);

        var rate = Assert.Single(rates);
        Assert.Equal("Доллар США", rate.Name);
        Assert.Equal("https://cbr.example/scripts/XML_daily.asp", handler.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task FetchRatesAsync_throwsWhenCbrReturnsFailureStatus()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://cbr.example/") };
        var source = new CbrRateSource(client);

        await Assert.ThrowsAsync<HttpRequestException>(() => source.FetchRatesAsync(CancellationToken.None));
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(responseFactory(request));
        }
    }
}
