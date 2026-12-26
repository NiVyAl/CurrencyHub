using System.IdentityModel.Tokens.Jwt;
using System.Text;
using FinanceService.Api;
using FinanceService.Application;
using FinanceService.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT access token."
    });
    options.OperationFilter<AuthorizeOperationFilter>();
});
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection.");
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Configure Jwt:Key using the same secret as UserService.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key must contain at least 32 UTF-8 bytes.");

builder.Services.AddFinanceInfrastructure(connectionString);
builder.Services.AddScoped<GetCurrenciesHandler>();
builder.Services.AddScoped<GetFavoriteRatesHandler>();
builder.Services.AddScoped<UpdateCurrencyRatesHandler>();
builder.Services.AddHttpClient<ICurrencyRateSource, CbrRateSource>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Cbr:BaseUrl"] ?? "http://www.cbr.ru/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHostedService<CurrencyRateUpdater>(); // Если понадобится гарантированный запуск строго по расписанию — переписать на джобу в Hangfire.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "CurrencyHub",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "CurrencyHubClients",
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var tokenId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            var repository = context.HttpContext.RequestServices.GetRequiredService<ICurrencyRateRepository>();
            if (string.IsNullOrEmpty(tokenId) || await repository.IsTokenRevokedAsync(tokenId, context.HttpContext.RequestAborted))
                context.Fail("The access token is invalid or has been revoked.");
        }
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapCurrencyEndpoints();
app.Run();

public partial class Program;
