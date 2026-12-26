using System.Text;
using Microsoft.Extensions.Configuration;

namespace CurrencyHub.Authentication;

public static class JwtAuthenticationSettings
{
    public const string DefaultIssuer = "CurrencyHub";
    public const string DefaultAudience = "CurrencyHubClients";

    public static byte[] GetSigningKeyBytes(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Configure Jwt:Key using a secret of at least 32 characters.");
        var keyBytes = Encoding.UTF8.GetBytes(key);
        if (keyBytes.Length < 32)
            throw new InvalidOperationException("Jwt:Key must contain at least 32 UTF-8 bytes.");

        return keyBytes;
    }
}
