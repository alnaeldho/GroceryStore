
using GroceryStore.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<CartItem> CartItems => Set<CartItem>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            
            mb.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
            mb.Entity<Product>()
              .Property(p => p.Category)
              .HasConversion<string>()  
              .HasMaxLength(50)
              .IsRequired();

            
            mb.Entity<Product>().HasQueryFilter(p => !p.IsDeleted);

            
            mb.Entity<Product>().HasIndex(p => new { p.IsDeleted, p.Name });
            mb.Entity<Product>().HasIndex(p => p.Category);

            // OrderItem
            mb.Entity<OrderItem>().Property(oi => oi.PriceAtPurchase).HasPrecision(18, 2);
            mb.Entity<OrderItem>()
              .HasOne(oi => oi.Product).WithMany()
              .HasForeignKey(oi => oi.ProductId)
              .OnDelete(DeleteBehavior.Restrict);

            // CartItem
            mb.Entity<CartItem>()
              .HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();
            mb.Entity<CartItem>()
              .HasOne(c => c.User).WithMany()
              .HasForeignKey(c => c.UserId)
              .OnDelete(DeleteBehavior.Cascade);
            mb.Entity<CartItem>()
              .HasOne(c => c.Product).WithMany()
              .HasForeignKey(c => c.ProductId)
              .OnDelete(DeleteBehavior.Cascade);

            // Order
            mb.Entity<Order>()
              .HasOne(o => o.User).WithMany()
              .HasForeignKey(o => o.UserId)
              .OnDelete(DeleteBehavior.Restrict);
            mb.Entity<Order>()
              .HasMany(o => o.OrderItems).WithOne(oi => oi.Order)
              .HasForeignKey(oi => oi.OrderId)
              .OnDelete(DeleteBehavior.Cascade);

            mb.Entity<Order>().HasIndex(o => new { o.UserId, o.OrderDate });
        }
    }
}
