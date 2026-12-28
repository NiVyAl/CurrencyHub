using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CurrencyHub.Authentication;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddCurrencyHubJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var keyBytes = JwtAuthenticationSettings.GetSigningKeyBytes(configuration);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = configuration["Jwt:Issuer"] ?? JwtAuthenticationSettings.DefaultIssuer,
                ValidateAudience = true,
                ValidAudience = configuration["Jwt:Audience"] ?? JwtAuthenticationSettings.DefaultAudience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                ValidateLifetime = true,
                ClockSkew = JwtAuthenticationSettings.ClockSkew
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var tokenId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                    var revocationChecker = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationChecker>();
                    if (string.IsNullOrEmpty(tokenId) || await revocationChecker.IsTokenRevokedAsync(tokenId, context.HttpContext.RequestAborted))
                        context.Fail("The access token is invalid or has been revoked.");
                }
            };
        });
        services.AddAuthorization();
        return services;
    }
}
