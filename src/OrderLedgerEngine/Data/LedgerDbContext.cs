using Microsoft.EntityFrameworkCore;
using OrderLedgerEngine.Models;

namespace OrderLedgerEngine.Data;

public class LedgerDbContext : DbContext
{
    public LedgerDbContext(DbContextOptions<LedgerDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Map Customer entity to existing lowercase PostgreSQL table
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(e => e.CustomerId).HasName("customer_id");
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.FirstName).HasColumnName("first_name").HasMaxLength(50);
            entity.Property(e => e.LastName).HasColumnName("last_name").HasMaxLength(50);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        // Map Order entity to existing lowercase PostgreSQL table
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(e => e.OrderId).HasName("order_id");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.OrderDate).HasColumnName("order_date").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.OrderAmount).HasColumnName("order_amount").HasColumnType("numeric(12,2)");
            entity.Property(e => e.OrderStatus).HasColumnName("order_status").HasMaxLength(20);
            entity.Property(e => e.PaymentMethod).HasColumnName("payment_method").HasMaxLength(30);

            // Explicitly declare Foreign Key relationship mapping
            entity.HasOne(d => d.Customer)
                  .WithMany(p => p.Orders)
                  .HasForeignKey(d => d.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("fk_customer");
        });
    }
}