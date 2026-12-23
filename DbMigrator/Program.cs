using System.Reflection;
using Npgsql;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection or DATABASE_CONNECTION_STRING.");
}

var resourceName = "DbMigrator.Migrations.001_InitialSchema.pgsql";
await using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
    ?? throw new InvalidOperationException($"Embedded migration '{resourceName}' was not found.");
using var reader = new StreamReader(resource);
var sql = await reader.ReadToEndAsync();

await using var connection = new NpgsqlConnection(connectionString);
await connection.OpenAsync();
await using var command = new NpgsqlCommand(sql, connection);
await command.ExecuteNonQueryAsync();

Console.WriteLine("Database schema is up to date.");
