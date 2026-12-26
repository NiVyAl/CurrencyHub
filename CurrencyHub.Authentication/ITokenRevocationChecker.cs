namespace CurrencyHub.Authentication;

public interface ITokenRevocationChecker
{
    Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken);
}
