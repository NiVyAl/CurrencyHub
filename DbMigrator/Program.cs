using CurrencyHub.Persistence;
using Microsoft.EntityFrameworkCore;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection or DATABASE_CONNECTION_STRING.");
}

var options = new DbContextOptionsBuilder<CurrencyHubDbContext>()
    .UseNpgsql(connectionString, postgres => postgres.MigrationsAssembly("DbMigrator"))
    .Options;

await using var dbContext = new CurrencyHubDbContext(options);
await dbContext.Database.MigrateAsync();

Console.WriteLine("Database migrations are up to date.");
