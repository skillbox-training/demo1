using Microsoft.EntityFrameworkCore;
using Receipts.Domain;

namespace Receipts.Infrastructure;

public sealed class ReceiptsDbContext(DbContextOptions<ReceiptsDbContext> options) : DbContext(options)
{
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptItem> ReceiptItems => Set<ReceiptItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Receipt>(e =>
        {
            e.ToTable("receipts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Total).HasColumnType("numeric(18,2)");
            e.Property(x => x.RawJson).HasColumnType("jsonb");
            e.HasMany(x => x.Items).WithOne(x => x.Receipt!).HasForeignKey(x => x.ReceiptId);
        });

        modelBuilder.Entity<ReceiptItem>(e =>
        {
            e.ToTable("receipt_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Price).HasColumnType("numeric(18,2)");
        });
    }
}
