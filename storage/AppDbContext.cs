using Microsoft.EntityFrameworkCore;

namespace studenskoZivljenje.Storage;

public class AppDbContext : DbContext
{
    public DbSet<UserEntity> Users { get; set; }
    public DbSet<UserRestaurantEntity> UserRestaurants { get; set; }
    public DbSet<RestaurantEntity> Restaurants { get; set; }
    public DbSet<MenuItemEntity> MenuItems { get; set; }
    public DbSet<MenuItemTypeEntity> MenuItemTypes { get; set; }
    public DbSet<RefreshTokenEntity> RefreshTokens { get; set; }

    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=storage/app.db");
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRestaurantEntity>()
            .HasKey(ur => new { ur.UserId, ur.RestaurantId });

        modelBuilder.Entity<UserRestaurantEntity>()
            .HasOne(ur => ur.UserEntity)
            .WithMany(u => u.UserRestaurants)
            .HasForeignKey(ur => ur.UserId);

        modelBuilder.Entity<UserRestaurantEntity>()
            .HasOne(ur => ur.RestaurantEntity)
            .WithMany(r => r.UserRestaurants)
            .HasForeignKey(ur => ur.RestaurantId);
    }
}