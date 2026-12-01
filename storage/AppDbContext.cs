using Microsoft.EntityFrameworkCore;

namespace studenskoZivljenje.Storage;

public class AppDbContext : DbContext
{
    public DbSet<UserEntity> Users { get; set; }

    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=storage/app.db");
    }
}