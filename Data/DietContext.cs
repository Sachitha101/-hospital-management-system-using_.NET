// Topic Tags: Data+Migrations; QA+Performance
// Role: Unified EF Core context (diet + clinical entities); configures relationships, indexes, seed + schema patching.

using Microsoft.EntityFrameworkCore;

namespace Win_Forms_App.Data;

internal static class SchemaPatcher
{
    private static bool _mealPlanPatched;
    public static void PatchMealPlan(DbContext db)
    {
        if (_mealPlanPatched) return; // run once per process
        try
        {
            // Add columns if they do not exist (backwards compatibility)
            db.Database.ExecuteSqlRaw("IF COL_LENGTH('MealPlans','Status') IS NULL ALTER TABLE MealPlans ADD Status int NOT NULL DEFAULT 0;");
            db.Database.ExecuteSqlRaw("IF COL_LENGTH('MealPlans','CreatedByUserId') IS NULL ALTER TABLE MealPlans ADD CreatedByUserId int NULL;");
            db.Database.ExecuteSqlRaw("IF COL_LENGTH('MealPlans','RejectionReason') IS NULL ALTER TABLE MealPlans ADD RejectionReason nvarchar(400) NULL;");
            // Backfill legacy confirmed plans => Approved (Status = 2)
            db.Database.ExecuteSqlRaw("UPDATE MealPlans SET Status = 2 WHERE Confirmed = 1 AND (Status = 0 OR Status IS NULL OR Status = 1);");
        }
        catch { /* ignore - keep app running */ }
        _mealPlanPatched = true;
    }
}

public class DietContext : DbContext
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<FoodItem> FoodItems => Set<FoodItem>();
    public DbSet<DietEntry> DietEntries => Set<DietEntry>();
    public DbSet<DietEntryItem> DietEntryItems => Set<DietEntryItem>();

    // New entities
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<MealPlanItem> MealPlanItems => Set<MealPlanItem>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<VitalRecord> VitalRecords => Set<VitalRecord>();
    public DbSet<Observation> Observations => Set<Observation>();

    // Auth & roles
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Nurse> Nurses => Set<Nurse>();
    public DbSet<Doctor> Doctors => Set<Doctor>();

    // Appointments
    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DietContext() : base()
    {
        try { Database.EnsureCreated(); SchemaPatcher.PatchMealPlan(this); } catch { }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            // Use a dedicated LocalDB database name (no file attachment) to avoid file lock conflicts
            var cs = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=AyurvedApp_v2;Integrated Security=True;Connect Timeout=30;MultipleActiveResultSets=True;Trust Server Certificate=True";
            optionsBuilder.UseSqlServer(cs);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DietEntryItem>()
            .HasOne(d => d.DietEntry)
            .WithMany(e => e.Items)
            .HasForeignKey(d => d.DietEntryId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<DietEntryItem>()
            .HasOne(d => d.FoodItem)
            .WithMany()
            .HasForeignKey(d => d.FoodItemId);

        modelBuilder.Entity<MealPlanItem>()
            .HasOne(i => i.MealPlan)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.MealPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MealPlanItem>()
            .HasOne(i => i.FoodItem)
            .WithMany()
            .HasForeignKey(i => i.FoodItemId);

        // Users
        modelBuilder.Entity<AppUser>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<Nurse>()
            .HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Doctor>()
            .HasOne(d => d.User)
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // MealPlan auditing + new status enum
        modelBuilder.Entity<MealPlan>().Property(p => p.SubmittedByRole).HasConversion<int>();
        modelBuilder.Entity<MealPlan>().Property(p => p.ConfirmationMode).HasConversion<int>();
        modelBuilder.Entity<MealPlan>().Property(p => p.Status).HasConversion<int>();

        // Indexes
        modelBuilder.Entity<VitalRecord>().HasIndex(v => new { v.PatientId, v.RecordedAt });
        modelBuilder.Entity<DietEntry>().HasIndex(e => new { e.PatientId, e.Date });
        modelBuilder.Entity<Observation>().HasIndex(o => new { o.PatientId, o.ObservedAt });
        modelBuilder.Entity<MealPlan>().HasIndex(m => new { m.PatientId, m.Date });
        modelBuilder.Entity<Prescription>().HasIndex(p => new { p.PatientId, p.Date });
        modelBuilder.Entity<Appointment>().HasIndex(a => new { a.PatientId, a.StartsAt });

        modelBuilder.Entity<Patient>().Property(p => p.Name).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<FoodItem>().Property(f => f.Name).HasMaxLength(200).IsRequired();

        // Seed foods & admin
        modelBuilder.Entity<FoodItem>().HasData(
            new FoodItem { Id = 1, Name = "Boiled Rice", Calories = 130, Protein = 2.5, Carbs = 28, Fat = 0.3 },
            new FoodItem { Id = 2, Name = "Dhal Curry", Calories = 150, Protein = 9, Carbs = 20, Fat = 3 },
            new FoodItem { Id = 3, Name = "Chicken (100g)", Calories = 165, Protein = 31, Carbs = 0, Fat = 3.6 }
        );

        modelBuilder.Entity<AppUser>().HasData(new AppUser
        {
            Id = 1,
            Username = "admin",
            Password = "Admin1234",
            Role = UserRole.Admin
        });
    }
}
