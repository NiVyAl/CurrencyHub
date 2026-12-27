using Microsoft.EntityFrameworkCore;
using UserService.Domain;

namespace CurrencyHub.Persistence;

public sealed class CurrencyHubDbContext(DbContextOptions<CurrencyHubDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<CurrencyRecord> Currencies => Set<CurrencyRecord>();
    public DbSet<UserFavorite> Favorites => Set<UserFavorite>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("user");
            entity.HasKey(user => user.Id).HasName("user_pkey");
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.HasAlternateKey(user => user.Name).HasName("user_name_key");
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(user => user.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<CurrencyRecord>(entity =>
        {
            entity.ToTable("currency");
            entity.HasKey(currency => currency.Id).HasName("currency_pkey");
            entity.Property(currency => currency.Id).HasColumnName("id").HasMaxLength(32);
            entity.Property(currency => currency.Code).HasColumnName("code").HasMaxLength(3);
            entity.HasAlternateKey(currency => currency.Code).HasName("currency_code_key");
            entity.Property(currency => currency.Name).HasColumnName("name").HasMaxLength(200);
            entity.Property(currency => currency.Rate).HasColumnName("rate").HasPrecision(20, 10);
            entity.ToTable(table => table.HasCheckConstraint("currency_rate_check", "rate > 0"));
            entity.Property(currency => currency.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<UserFavorite>(entity =>
        {
            entity.ToTable("user_favorite_currency");
            entity.HasKey(favorite => new { favorite.UserId, favorite.CurrencyId }).HasName("user_favorite_currency_pkey");
            entity.Property(favorite => favorite.UserId).HasColumnName("user_id");
            entity.Property(favorite => favorite.CurrencyId).HasColumnName("currency_id").HasMaxLength(32);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(favorite => favorite.UserId)
                .HasConstraintName("user_favorite_currency_user_id_fkey").OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<CurrencyRecord>().WithMany().HasForeignKey(favorite => favorite.CurrencyId)
                .HasConstraintName("user_favorite_currency_currency_id_fkey").OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RevokedToken>(entity =>
        {
            entity.ToTable("revoked_jwt");
            entity.HasKey(token => token.TokenId).HasName("revoked_jwt_pkey");
            entity.HasIndex(token => token.ExpiresAt).HasDatabaseName("ix_revoked_jwt_expires_at");
            entity.Property(token => token.TokenId).HasColumnName("token_id").HasMaxLength(128);
            entity.Property(token => token.ExpiresAt).HasColumnName("expires_at");
        });
    }
}
