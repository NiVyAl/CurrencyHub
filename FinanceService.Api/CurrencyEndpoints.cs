using System.IdentityModel.Tokens.Jwt;
using FinanceService.Application;

namespace FinanceService.Api;

public static class CurrencyEndpoints
{
    public static IEndpointRouteBuilder MapCurrencyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/currencies", async (
            GetCurrenciesHandler handler,
            CancellationToken cancellationToken) =>
        {
            return Results.Ok(await handler.Handle(new GetCurrenciesQuery(), cancellationToken));
        });

        endpoints.MapGet("/api/currencies/favorites", async (
            HttpContext context,
            GetFavoriteRatesHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
                return Results.Unauthorized();

            var rates = await handler.Handle(new GetFavoriteRatesQuery(userId), cancellationToken);
            return Results.Ok(rates);
        }).RequireAuthorization();

        return endpoints;
    }
}
