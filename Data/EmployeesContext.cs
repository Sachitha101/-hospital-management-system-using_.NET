using Microsoft.EntityFrameworkCore;

namespace Win_Forms_App.Data;

public class EmployeesContext : DbContext
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Nurse> Nurses => Set<Nurse>();
    public DbSet<Doctor> Doctors => Set<Doctor>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(DbConnections.Employees);
    }

    protected override void OnModelCreating(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<Nurse>().HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Doctor>().HasOne(d => d.User).WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AppUser>().Property(p => p.Role).HasConversion<int>();
        // Extended fields lengths
        modelBuilder.Entity<AppUser>().Property(p => p.Department).HasMaxLength(100);
        modelBuilder.Entity<AppUser>().Property(p => p.Phone).HasMaxLength(40);
        modelBuilder.Entity<AppUser>().Property(p => p.Email).HasMaxLength(200);
    }
}
