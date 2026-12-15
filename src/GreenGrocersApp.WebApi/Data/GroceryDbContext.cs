using GreenGrocersApp.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GreenGrocersApp.WebApi.Data;

public class GroceryDbContext(DbContextOptions<GroceryDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Product>().Property(p => p.Name).HasMaxLength(200).IsRequired();
        b.Entity<Product>().Property(p => p.Price).HasPrecision(10, 2);
        b.Entity<Cart>().HasIndex(c => c.SessionId).IsUnique();
    }
}
