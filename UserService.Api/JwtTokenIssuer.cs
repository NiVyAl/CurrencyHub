using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CurrencyHub.Authentication;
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
        var keyBytes = JwtAuthenticationSettings.GetSigningKeyBytes(configuration);
        _issuer = configuration["Jwt:Issuer"] ?? JwtAuthenticationSettings.DefaultIssuer;
        _audience = configuration["Jwt:Audience"] ?? JwtAuthenticationSettings.DefaultAudience;
        _lifetime = TimeSpan.FromMinutes(configuration.GetValue("Jwt:LifetimeMinutes", 60));
        _credentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);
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
