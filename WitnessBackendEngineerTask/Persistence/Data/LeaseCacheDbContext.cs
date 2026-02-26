using Microsoft.EntityFrameworkCore;
using Persistence.Models;

namespace Persistence.Data;

/// <summary>
/// Entity Framework DbContext for lease cache entries.
/// </summary>
public class LeaseCacheDbContext : DbContext
{
    public LeaseCacheDbContext(DbContextOptions<LeaseCacheDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets or sets the cache entries table.
    /// </summary>
    public DbSet<CacheEntry> CacheEntries { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CacheEntry>(entity =>
        {
            entity.HasKey(e => e.TitleNumber);
            
            entity.Property(e => e.TitleNumber)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Status)
                .IsRequired()
                .HasConversion<string>();

            entity.Property(e => e.DataJson)
                .HasColumnType("TEXT");

            entity.Property(e => e.ErrorMessage)
                .HasMaxLength(2000);

            entity.Property(e => e.CreatedAt)
                .IsRequired();

            entity.Property(e => e.UpdatedAt)
                .IsRequired();

            entity.HasIndex(e => e.Status);
        });
    }
}
