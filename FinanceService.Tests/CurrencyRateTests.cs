using FinanceService.Application;
using FinanceService.Domain;
using FinanceService.Infrastructure;

namespace FinanceService.Tests;

public sealed class CurrencyRateTests
{
    [Fact]
    public void Parse_normalizesCbrValueByNominal()
    {
        const string xml = """
            <ValCurs Date="01.01.2025" name="Foreign Currency Market">
              <Valute ID="R01235">
                <NumCode>840</NumCode>
                <CharCode>USD</CharCode>
                <Nominal>10</Nominal>
                <Name>Доллар США</Name>
                <Value>123,45</Value>
              </Valute>
            </ValCurs>
            """;

        var fetchedAt = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var rates = CbrXmlParser.Parse(xml, fetchedAt);

        var rate = Assert.Single(rates);
        Assert.Equal("R01235", rate.Id);
        Assert.Equal("USD", rate.Code);
        Assert.Equal(12.345m, rate.Rate);
        Assert.Equal(fetchedAt, rate.UpdatedAt);
    }

    [Fact]
    public void Parse_rejectsDtdDeclarations()
    {
        const string xml = "<!DOCTYPE ValCurs [<!ENTITY xxe SYSTEM 'file:///etc/passwd'>]><ValCurs>&xxe;</ValCurs>";

        Assert.Throws<System.Xml.XmlException>(() => CbrXmlParser.Parse(xml));
    }

    [Fact]
    public void Parse_rejectsResponseWithoutCurrencies()
    {
        Assert.Throws<InvalidDataException>(() => CbrXmlParser.Parse("<ValCurs />"));
    }

    [Fact]
    public void Parse_rejectsCurrencyWithMissingRequiredFields()
    {
        const string xml = """
            <ValCurs>
              <Valute ID="R01235">
                <CharCode>USD</CharCode>
                <Nominal>1</Nominal>
                <Value>91,00</Value>
              </Valute>
            </ValCurs>
            """;

        Assert.Throws<InvalidDataException>(() => CbrXmlParser.Parse(xml));
    }

    [Fact]
    public void Parse_calculatesEachRateAndUsesProvidedTimestamp()
    {
        const string xml = """
            <ValCurs>
              <Valute ID="R01235"><CharCode>USD</CharCode><Name>US Dollar</Name><Nominal>1</Nominal><Value>91,00</Value></Valute>
              <Valute ID="R01239"><CharCode>EUR</CharCode><Name>Euro</Name><Nominal>2</Nominal><Value>180,00</Value></Valute>
            </ValCurs>
            """;
        var fetchedAt = new DateTimeOffset(2025, 2, 3, 4, 5, 6, TimeSpan.Zero);

        var rates = CbrXmlParser.Parse(xml, fetchedAt);

        Assert.Collection(rates,
            rate =>
            {
                Assert.Equal("R01235", rate.Id);
                Assert.Equal(91m, rate.Rate);
                Assert.Equal(fetchedAt, rate.UpdatedAt);
            },
            rate =>
            {
                Assert.Equal("R01239", rate.Id);
                Assert.Equal(90m, rate.Rate);
                Assert.Equal(fetchedAt, rate.UpdatedAt);
            });
    }

    [Fact]
    public async Task RefreshCurrencyRatesHandler_fetchesAndStoresRates()
    {
        var expected = new CurrencyRate("R01235", "USD", "US Dollar", 91m, DateTimeOffset.UtcNow);
        var repository = new FakeCurrencyRateRepository(expected);
        var handler = new RefreshCurrencyRatesHandler(new FakeCurrencyRateSource([expected]), repository);

        var count = await handler.Handle(CancellationToken.None);

        Assert.Equal(1, count);
        Assert.Equal([expected], repository.UpsertedRates);
    }

    [Fact]
    public async Task GetFavoriteRatesHandler_queriesOnlyForRequestedUser()
    {
        var userId = Guid.NewGuid();
        var expected = new CurrencyRate("R01235", "USD", "US Dollar", 91m, DateTimeOffset.UtcNow);
        var repository = new FakeCurrencyRateRepository(expected);
        var handler = new GetFavoriteRatesHandler(repository);

        var result = await handler.Handle(new GetFavoriteRatesQuery(userId), CancellationToken.None);

        Assert.Equal(userId, repository.RequestedUserId);
        Assert.Equal(expected, Assert.Single(result));
    }

    [Fact]
    public async Task GetCurrenciesHandler_returnsAvailableCurrencyIds()
    {
        var expected = new CurrencyRate("R01235", "USD", "US Dollar", 91m, DateTimeOffset.UtcNow);
        var handler = new GetCurrenciesHandler(new FakeCurrencyRateRepository(expected));

        var result = await handler.Handle(new GetCurrenciesQuery(), CancellationToken.None);

        Assert.Equal(expected, Assert.Single(result));
    }

    private sealed class FakeCurrencyRateSource(IReadOnlyList<CurrencyRate> rates) : ICurrencyRateSource
    {
        public Task<IReadOnlyList<CurrencyRate>> FetchRatesAsync(CancellationToken cancellationToken) => Task.FromResult(rates);
    }

    private sealed class FakeCurrencyRateRepository(CurrencyRate rate) : ICurrencyRateRepository
    {
        public Guid? RequestedUserId { get; private set; }
        public IReadOnlyCollection<CurrencyRate> UpsertedRates { get; private set; } = [];
        public Task UpsertRatesAsync(IReadOnlyCollection<CurrencyRate> rates, CancellationToken cancellationToken)
        {
            UpsertedRates = rates;
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<CurrencyRate>> GetCurrenciesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CurrencyRate>>([rate]);
        public Task<IReadOnlyList<CurrencyRate>> GetFavoriteRatesAsync(Guid userId, CancellationToken cancellationToken)
        {
            RequestedUserId = userId;
            return Task.FromResult<IReadOnlyList<CurrencyRate>>([rate]);
        }
        public Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken) => Task.FromResult(false);
    }
}
