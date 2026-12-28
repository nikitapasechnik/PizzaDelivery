using Microsoft.EntityFrameworkCore;
using PizzaDelivery.DAL.Entities;

namespace PizzaDelivery.DAL;

public sealed class PizzaDbContext : DbContext
{
    public PizzaDbContext(DbContextOptions<PizzaDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Coupon> Coupons => Set<Coupon>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<User>().HasIndex(x => x.Login).IsUnique();
        builder.Entity<RecipeIngredient>().HasKey(x => new { x.ProductVariantId, x.IngredientId });
        builder.Entity<CartIngredient>().HasKey(x => new { x.CartItemId, x.IngredientId });
        builder.Entity<OrderIngredient>().HasKey(x => new { x.OrderItemId, x.IngredientId });
        builder.Entity<Order>().HasIndex(x => new { x.UserId, x.AttemptId }).IsUnique();
        builder.Entity<Coupon>().HasIndex(x => x.SourceOrderId).IsUnique();
    }
}
