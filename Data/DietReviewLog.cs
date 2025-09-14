using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient; // added for SqlException
using System.IO; // added for file deletion

namespace Win_Forms_App.Data;

public class DietReviewLog
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public DateOnly Date { get; set; } // diet entry date
    public int DoctorUserId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty; // free text suggestions / changes
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool Applied { get; set; } // whether nurse updated entry / plan accordingly
    public DateTime? AppliedAt { get; set; }
}

public class LogContext : DbContext
{
    public DbSet<DietReviewLog> DietReviewLogs => Set<DietReviewLog>();

    public LogContext()
    {
        // Attempt normal creation first. If a known corruption / mismatch occurs, delete files and recreate.
        try
        {
            Database.EnsureCreated();
        }
        catch (SqlException ex) when (NeedsRebuild(ex))
        {
            TryRecreatePhysicalFiles("Log.mdf");
            try { Database.EnsureCreated(); } catch { }
        }
        catch { /* swallow (legacy behavior) */ }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(DbConnections.Log);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DietReviewLog>().HasIndex(l => new { l.PatientId, l.Date });
        modelBuilder.Entity<DietReviewLog>().Property(l => l.DoctorName).HasMaxLength(120);
        modelBuilder.Entity<DietReviewLog>().Property(l => l.Notes).HasMaxLength(2000);
    }

    private static bool NeedsRebuild(SqlException ex)
    {
        var msg = ex.Message.ToLowerInvariant();
        // Typical indicators of broken or mismatched MDF/LDF pair
        return msg.Contains("does not match the primary file") ||
               msg.Contains("failed. a database with the same name exists") ||
               msg.Contains("cannot be opened") && msg.Contains("log");
    }

    private static void TryRecreatePhysicalFiles(string mdfFileName)
    {
        try
        {
            // Resolve |DataDirectory|
            var dataDirObj = AppDomain.CurrentDomain.GetData("DataDirectory");
            string dataDir = dataDirObj as string ?? AppContext.BaseDirectory;
            var mdfPath = Path.Combine(dataDir, "DataBase", mdfFileName);
            // LocalDB default log naming: <BaseName>_log.ldf (e.g., Log_log.ldf)
            var baseName = Path.GetFileNameWithoutExtension(mdfFileName);
            var ldfPath = Path.Combine(dataDir, "DataBase", baseName + "_log.ldf");

            // Best-effort close connections by letting GC finalize previous contexts; direct detach not required if attach-on-connect.
            if (File.Exists(mdfPath))
            {
                try { File.Delete(mdfPath); } catch { }
            }
            if (File.Exists(ldfPath))
            {
                try { File.Delete(ldfPath); } catch { }
            }
        }
        catch { /* ignore */ }
    }
}
