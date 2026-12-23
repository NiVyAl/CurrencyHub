using FinanceService.Domain;
using Microsoft.EntityFrameworkCore;

namespace FinanceService.Infrastructure;

public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<CurrencyRecord> Currencies => Set<CurrencyRecord>();
    public DbSet<UserFavorite> Favorites => Set<UserFavorite>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CurrencyRecord>(entity =>
        {
            entity.ToTable("currency");
            entity.HasKey(currency => currency.Id);
            entity.Property(currency => currency.Id).HasColumnName("id").HasMaxLength(32);
            entity.Property(currency => currency.Code).HasColumnName("code").HasMaxLength(3);
            entity.Property(currency => currency.Name).HasColumnName("name").HasMaxLength(200);
            entity.Property(currency => currency.Rate).HasColumnName("rate").HasPrecision(20, 10);
            entity.Property(currency => currency.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<UserFavorite>(entity =>
        {
            entity.ToTable("user_favorite_currency");
            entity.HasKey(favorite => new { favorite.UserId, favorite.CurrencyId });
            entity.Property(favorite => favorite.UserId).HasColumnName("user_id");
            entity.Property(favorite => favorite.CurrencyId).HasColumnName("currency_id").HasMaxLength(32);
        });

        modelBuilder.Entity<RevokedToken>(entity =>
        {
            entity.ToTable("revoked_jwt");
            entity.HasKey(token => token.TokenId);
            entity.Property(token => token.TokenId).HasColumnName("token_id").HasMaxLength(128);
            entity.Property(token => token.ExpiresAt).HasColumnName("expires_at");
        });
    }
}

public sealed class CurrencyRecord
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class UserFavorite
{
    public Guid UserId { get; set; }
    public string CurrencyId { get; set; } = string.Empty;
}

public sealed class RevokedToken
{
    public string TokenId { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
}
