using Microsoft.EntityFrameworkCore;
using UTS_IF133_InventoryApi.Models;

namespace UTS_IF133_InventoryApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(e =>
        {
            e.Property(p => p.Code).IsRequired().HasMaxLength(20);
            e.Property(p => p.Name).IsRequired().HasMaxLength(100);
            e.Property(p => p.Price).HasPrecision(18, 2);
            // Code harus unik -> dasar untuk respons 409 Conflict
            e.HasIndex(p => p.Code).IsUnique();
        });
    }
}
