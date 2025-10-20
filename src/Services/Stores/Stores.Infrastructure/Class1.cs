using Microsoft.EntityFrameworkCore;
using Stores.Domain;

namespace Stores.Infrastructure;

public sealed class StoresDbContext(DbContextOptions<StoresDbContext> options) : DbContext(options)
{
    public DbSet<StoreCategory> StoreCategories => Set<StoreCategory>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Cashier> Cashiers => Set<Cashier>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoreCategory>(e =>
        {
            e.ToTable("store_categories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<Store>(e =>
        {
            e.ToTable("stores");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<Branch>(e =>
        {
            e.ToTable("branches");
            e.HasKey(x => x.Id);
            e.Property(x => x.Address).IsRequired().HasMaxLength(500);
            e.HasOne(x => x.Store).WithMany().HasForeignKey(x => x.StoreId);
        });

        modelBuilder.Entity<Cashier>(e =>
        {
            e.ToTable("cashiers");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId);
        });
    }
}
