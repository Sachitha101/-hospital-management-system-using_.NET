using Microsoft.EntityFrameworkCore;

namespace Win_Forms_App.Data;

public class PatientsContext : DbContext
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<VitalRecord> VitalRecords => Set<VitalRecord>();
    public DbSet<Observation> Observations => Set<Observation>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(DbConnections.Patients);
    }

    protected override void OnModelCreating(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VitalRecord>().HasIndex(v => new { v.PatientId, v.RecordedAt });
        modelBuilder.Entity<Observation>().HasIndex(o => new { o.PatientId, o.ObservedAt });
        modelBuilder.Entity<Appointment>().HasIndex(a => new { a.PatientId, a.StartsAt });
        modelBuilder.Entity<Prescription>().HasIndex(p => new { p.PatientId, p.Date });
        modelBuilder.Entity<Patient>().Property(p => p.Name).HasMaxLength(200).IsRequired();
    }
}
