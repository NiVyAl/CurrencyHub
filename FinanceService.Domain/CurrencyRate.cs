namespace FinanceService.Domain;

public sealed record CurrencyRate(string Id, string Code, string Name, decimal Rate, DateTimeOffset UpdatedAt);
