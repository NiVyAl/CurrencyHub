using FinanceService.Application;
using System.Net.Http;
using System.Text;

namespace FinanceService.Infrastructure;

public sealed class CbrRateSource(HttpClient httpClient) : ICurrencyRateSource
{
    static CbrRateSource() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public async Task<IReadOnlyList<FinanceService.Domain.CurrencyRate>> FetchRatesAsync(CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync("scripts/XML_daily.asp", cancellationToken);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var charset = response.Content.Headers.ContentType?.CharSet?.Trim('"');
        var encoding = string.IsNullOrWhiteSpace(charset) ? Encoding.UTF8 : Encoding.GetEncoding(charset);
        var xml = encoding.GetString(content);
        return CbrXmlParser.Parse(xml);
    }
}
