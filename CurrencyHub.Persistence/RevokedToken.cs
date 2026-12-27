namespace CurrencyHub.Persistence;

public sealed class RevokedToken
{
    public string TokenId { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
}
