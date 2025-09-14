using Microsoft.EntityFrameworkCore;
using System;

namespace Win_Forms_App.Data;

// Admin-authored shared medical history entries (independent of vitals / prescriptions)
public class SharedMedicalHistoryEntry
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public DateTime When { get; set; } = DateTime.UtcNow; // exact timestamp
    public string Type { get; set; } = string.Empty;      // Consultation / Diagnosis / Treatment / Procedure / Admission / Vaccination / Follow-up / Note
    public string Info { get; set; } = string.Empty;      // concise summary
    public int? CreatedByUserId { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}

public class MedicalContext : DbContext
{
    public DbSet<SharedMedicalHistoryEntry> SharedMedicalHistory => Set<SharedMedicalHistoryEntry>();

    public MedicalContext()
    {
        try { Database.EnsureCreated(); } catch { }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(DbConnections.Medical);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SharedMedicalHistoryEntry>().HasIndex(e => new { e.PatientId, e.When });
        modelBuilder.Entity<SharedMedicalHistoryEntry>().Property(e => e.Type).HasMaxLength(60).IsRequired();
        modelBuilder.Entity<SharedMedicalHistoryEntry>().Property(e => e.Info).HasMaxLength(1000).IsRequired();
        modelBuilder.Entity<SharedMedicalHistoryEntry>().Property(e => e.CreatedByName).HasMaxLength(120);
    }
}
