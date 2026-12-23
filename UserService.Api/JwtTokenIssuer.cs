using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using UserService.Application;

namespace UserService.Api;

public sealed class JwtTokenIssuer : ITokenIssuer
{
    private readonly string _issuer;
    private readonly string _audience;
    private readonly SigningCredentials _credentials;
    private readonly TimeSpan _lifetime;

    public JwtTokenIssuer(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"] ?? throw new InvalidOperationException("Configure Jwt:Key using a secret of at least 32 characters.");
        if (Encoding.UTF8.GetByteCount(key) < 32)
            throw new InvalidOperationException("Jwt:Key must contain at least 32 UTF-8 bytes.");

        _issuer = configuration["Jwt:Issuer"] ?? "CurrencyHub";
        _audience = configuration["Jwt:Audience"] ?? "CurrencyHubClients";
        _lifetime = TimeSpan.FromMinutes(configuration.GetValue("Jwt:LifetimeMinutes", 60));
        _credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
    }

    public IssuedToken Issue(Guid userId, string userName)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.Add(_lifetime);
        var tokenId = Guid.NewGuid().ToString("N");
        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, tokenId),
                new Claim(JwtRegisteredClaimNames.Name, userName)
            ],
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _credentials);

        return new IssuedToken(new JwtSecurityTokenHandler().WriteToken(token), tokenId, expiresAt);
    }
}
