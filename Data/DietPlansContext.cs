using Microsoft.EntityFrameworkCore;

namespace Win_Forms_App.Data;

internal static class DietPlansSchemaPatcher
{
    private static bool _patched;
    public static void Patch(DbContext db)
    {
        if (_patched) return;
        try
        {
            db.Database.ExecuteSqlRaw("IF COL_LENGTH('MealPlans','Status') IS NULL ALTER TABLE MealPlans ADD Status int NOT NULL DEFAULT 0;");
            db.Database.ExecuteSqlRaw("IF COL_LENGTH('MealPlans','CreatedByUserId') IS NULL ALTER TABLE MealPlans ADD CreatedByUserId int NULL;");
            db.Database.ExecuteSqlRaw("IF COL_LENGTH('MealPlans','RejectionReason') IS NULL ALTER TABLE MealPlans ADD RejectionReason nvarchar(400) NULL;");
            // Backfill: any legacy Confirmed rows become Approved (new status 2)
            db.Database.ExecuteSqlRaw("UPDATE MealPlans SET Status = 2 WHERE Confirmed = 1 AND (Status = 0 OR Status IS NULL OR Status = 1);");
        }
        catch { }
        _patched = true;
    }
}

public class DietPlansContext : DbContext
{
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<MealPlanItem> MealPlanItems => Set<MealPlanItem>();
    public DbSet<DietEntry> DietEntries => Set<DietEntry>();
    public DbSet<DietEntryItem> DietEntryItems => Set<DietEntryItem>();

    public DietPlansContext()
    {
        try { Database.EnsureCreated(); DietPlansSchemaPatcher.Patch(this); } catch { }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(DbConnections.Diet);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MealPlan>().Ignore(p => p.Patient);
        modelBuilder.Entity<DietEntry>().Ignore(e => e.Patient);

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

        modelBuilder.Entity<MealPlan>().Property(p => p.SubmittedByRole).HasConversion<int>();
        modelBuilder.Entity<MealPlan>().Property(p => p.ConfirmationMode).HasConversion<int>();
        modelBuilder.Entity<MealPlan>().Property(p => p.Status).HasConversion<int>(); // map new enum

        // Submission flags
        modelBuilder.Entity<DietEntry>().Property(e => e.SubmittedToDoctor).HasDefaultValue(false);
    }
}
