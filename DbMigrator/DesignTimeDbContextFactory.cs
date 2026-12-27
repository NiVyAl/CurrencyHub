using CurrencyHub.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DbMigrator;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CurrencyHubDbContext>
{
    public CurrencyHubDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING")
            ?? "Host=localhost;Port=5432;Database=currencyhub;Username=postgres;Password=dev-password";

        var options = new DbContextOptionsBuilder<CurrencyHubDbContext>()
            .UseNpgsql(connectionString, postgres => postgres.MigrationsAssembly("DbMigrator"))
            .Options;

        return new CurrencyHubDbContext(options);
    }
}
