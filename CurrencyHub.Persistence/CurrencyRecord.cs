namespace CurrencyHub.Persistence;

public sealed class CurrencyRecord
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
