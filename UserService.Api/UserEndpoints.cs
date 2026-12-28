using System.IdentityModel.Tokens.Jwt;
using System.Text;
using UserService.Application;

namespace UserService.Api;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/api/users");

        users.MapPost("/register", async (RegisterRequest request, RegisterUserHandler handler, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
                return Results.BadRequest(new { error = "Name must not exceed 100 characters." });

            if (string.IsNullOrWhiteSpace(request.Password) || Encoding.UTF8.GetByteCount(request.Password) > 72)
                return Results.BadRequest(new { error = "Password must not exceed 72 UTF-8 bytes." });

            var result = await handler.Handle(new RegisterUserCommand(request.Name, request.Password), cancellationToken);
            if (result.IsSuccess)
                return Results.Created("/api/users/me", new { request.Name });

            return result.Failure switch
            {
                CreateUserFailure.UserAlreadyExists => Results.Conflict(new { error = result.Error }),
                _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Could not create user.")
            };
        });

        users.MapPost("/login", async (LoginRequest request, LoginUserHandler handler, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
                return Results.BadRequest(new { error = "Name must not exceed 100 characters." });

            if (string.IsNullOrWhiteSpace(request.Password) || Encoding.UTF8.GetByteCount(request.Password) > 72)
                return Results.BadRequest(new { error = "Password must not exceed 72 UTF-8 bytes." });

            var token = await handler.Handle(new LoginUserCommand(request.Name, request.Password), cancellationToken);
            return token is null
                ? Results.Unauthorized()
                : Results.Ok(new { accessToken = token.Value, tokenType = "Bearer", expiresAt = token.ExpiresAt });
        });

        users.MapPost("/logout", async (HttpContext context, LogoutUserHandler handler, CancellationToken cancellationToken) =>
        {
            var tokenId = context.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            var expiration = context.User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
            if (tokenId is null || !long.TryParse(expiration, out var seconds))
                return Results.Unauthorized();

            await handler.Handle(new LogoutUserCommand(tokenId, DateTimeOffset.FromUnixTimeSeconds(seconds)), cancellationToken);
            return Results.NoContent();
        }).RequireAuthorization();

        users.MapGet("/me/favorites", async (HttpContext context, GetFavoritesHandler handler, CancellationToken cancellationToken) =>
        {
            return Guid.TryParse(context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
                ? Results.Ok(await handler.Handle(new GetFavoritesQuery(userId), cancellationToken))
                : Results.Unauthorized();
        }).RequireAuthorization();

        users.MapPut("/me/favorites/{currencyId}", async (string currencyId, HttpContext context, AddFavoriteHandler handler, CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
                return Results.Unauthorized();

            var result = await handler.Handle(new AddFavoriteCommand(userId, currencyId), cancellationToken);
            return result switch
            {
                FavoriteMutationResult.Success => Results.NoContent(),
                FavoriteMutationResult.CurrencyNotFound => Results.NotFound(new { error = "Currency was not found." }),
                FavoriteMutationResult.AlreadyExists => Results.Conflict(new { error = "Currency is already a favorite." }),
                _ => Results.BadRequest()
            };
        }).RequireAuthorization();

        users.MapDelete("/me/favorites/{currencyId}", async (string currencyId, HttpContext context, RemoveFavoriteHandler handler, CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
                return Results.Unauthorized();

            var result = await handler.Handle(new RemoveFavoriteCommand(userId, currencyId), cancellationToken);
            return result == FavoriteMutationResult.Success
                ? Results.NoContent()
                : Results.NotFound(new { error = "Favorite currency was not found." });
        }).RequireAuthorization();

        return endpoints;
    }
}

public sealed record RegisterRequest
{
    public required string Name { get; init; }
    public required string Password { get; init; }
}

public sealed record LoginRequest
{
    public required string Name { get; init; }
    public required string Password { get; init; }
}
