using Microsoft.EntityFrameworkCore;

namespace Win_Forms_App.Data
{
    // Dedicated context for important app-wide logs and flags
    public class ImportentContext : DbContext
    {
        public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseSqlServer(DbConnections.Importent);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ErrorLog>().Property(p => p.Source).HasMaxLength(200);
            modelBuilder.Entity<ErrorLog>().Property(p => p.Message).HasMaxLength(4000);
        }
    }
}
