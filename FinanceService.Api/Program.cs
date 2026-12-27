using CurrencyHub.Authentication;
using FinanceService.Api;
using FinanceService.Application;
using FinanceService.Infrastructure;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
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
builder.Services.AddFinanceInfrastructure(connectionString);
builder.Services.AddScoped<GetCurrenciesHandler>();
builder.Services.AddScoped<GetFavoriteRatesHandler>();
builder.Services.AddScoped<RefreshCurrencyRatesHandler>();
builder.Services.AddHttpClient<ICurrencyRateSource, CbrRateSource>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Cbr:BaseUrl"] ?? "http://www.cbr.ru/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddCurrencyHubJwtAuthentication(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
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
