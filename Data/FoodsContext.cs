using Microsoft.EntityFrameworkCore;

namespace Win_Forms_App.Data;

public class FoodsContext : DbContext
{
    public DbSet<FoodItem> FoodItems => Set<FoodItem>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(DbConnections.Foods);
    }

    protected override void OnModelCreating(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FoodItem>().Property(f => f.Name).HasMaxLength(200).IsRequired();
    }
}
