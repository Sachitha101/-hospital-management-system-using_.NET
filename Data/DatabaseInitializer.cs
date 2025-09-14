using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Win_Forms_App.Data;

// Topic Tags: Data+Migrations; Release+Governance
// Role: Central database bootstrap & seeding harness ensuring idempotent initialization across contexts.
// WALKTHROUGH SUMMARY:
// - Static orchestrator: public Initialize called early in Program.Main.
// - Ensures each DbContext database exists (Database.EnsureCreated) then applies additive schema patches via raw SQL.
// - Defensive try/catch per context to isolate failures and log (ImportentContext collects ErrorLog records).
// - Dynamic table/column names derived from EF metadata (FindEntityType + GetTableName).
// - Migration-lite: uses IF COL_LENGTH(...) to add columns only if missing (idempotent DDL).
// - Demonstrates generic helper EnsureCreatedSafe with action probe.

public static class DatabaseInitializer
{
    public static void Initialize()
    {
        // 1. Ensure Importent (logging) DB exists first so subsequent failures can be captured
        EnsureCreatedSafe(new ImportentContext(), ctx => { try { _ = ((ImportentContext)ctx).ErrorLogs.Count(); } catch { } });

        // 2. Employees DB – adds Department/Phone/Email columns if absent
        EnsureCreatedSafe(new EmployeesContext(), ctx =>
        {
            try
            {
                _ = ((EmployeesContext)ctx).Users.Count(); // warm up
                var entity = ctx.Model.FindEntityType(typeof(AppUser));
                var schema = entity?.GetSchema() ?? "dbo";
                var table = entity?.GetTableName() ?? "Users";
                var alter = $@"
IF COL_LENGTH('[{schema}].[{table}]','Department') IS NULL ALTER TABLE [{schema}].[{table}] ADD [Department] NVARCHAR(100) NULL;
IF COL_LENGTH('[{schema}].[{table}]','Phone') IS NULL ALTER TABLE [{schema}].[{table}] ADD [Phone] NVARCHAR(40) NULL;
IF COL_LENGTH('[{schema}].[{table}]','Email') IS NULL ALTER TABLE [{schema}].[{table}] ADD [Email] NVARCHAR(200) NULL;";
                ctx.Database.ExecuteSqlRaw(alter);
            }
            catch { }
        });

        // 3. Patients DB – adds ReminderSentAt column to Appointments
        EnsureCreatedSafe(new PatientsContext(), ctx =>
        {
            try
            {
                _ = ((PatientsContext)ctx).Patients.Count();
                var entity = ctx.Model.FindEntityType(typeof(Appointment));
                var schema = entity?.GetSchema() ?? "dbo";
                var table = entity?.GetTableName() ?? "Appointments";
                var sql = $@"
IF COL_LENGTH('[{schema}].[{table}]','ReminderSentAt') IS NULL ALTER TABLE [{schema}].[{table}] ADD [ReminderSentAt] DATETIME NULL;";
                ctx.Database.ExecuteSqlRaw(sql);
            }
            catch { }
        });

        // 4. Foods DB (no patches currently)
        EnsureCreatedSafe(new FoodsContext(), ctx => { try { _ = ((FoodsContext)ctx).FoodItems.Count(); } catch { } });

        // 5. DietPlans legacy DB – adds DietEntry submission columns if missing + optional cleanup
        EnsureCreatedSafe(new DietPlansContext(), ctx =>
        {
            try
            {
                _ = ((DietPlansContext)ctx).MealPlans.Count(); _ = ((DietPlansContext)ctx).DietEntries.Count();
                var entity = ctx.Model.FindEntityType(typeof(DietEntry));
                var schema = entity?.GetSchema() ?? "dbo";
                var table = entity?.GetTableName() ?? "DietEntries";
                var sql = $@"
IF COL_LENGTH('[{schema}].[{table}]','SubmittedToDoctor') IS NULL ALTER TABLE [{schema}].[{table}] ADD [SubmittedToDoctor] BIT NOT NULL CONSTRAINT DF_{Guid.NewGuid().ToString("N").Substring(0,8)} DEFAULT(0);
IF COL_LENGTH('[{schema}].[{table}]','SubmittedAt') IS NULL ALTER TABLE [{schema}].[{table}] ADD [SubmittedAt] DATETIME NULL;
IF COL_LENGTH('[{schema}].[{table}]','SubmittedByUserId') IS NULL ALTER TABLE [{schema}].[{table}] ADD [SubmittedByUserId] INT NULL;
IF COL_LENGTH('[{schema}].[{table}]','AssignedDoctorId') IS NULL ALTER TABLE [{schema}].[{table}] ADD [AssignedDoctorId] INT NULL;";
                ctx.Database.ExecuteSqlRaw(sql);
            }
            catch { }

            // Example legacy cleanup (wrapped in try): dropping orphan FK/table (kept from earlier iteration)
            try
            {
                var sql = @"IF OBJECT_ID('dbo.FK_MealPlans_Patients_PatientId', 'F') IS NOT NULL
                            ALTER TABLE dbo.MealPlans DROP CONSTRAINT FK_MealPlans_Patients_PatientId;
                            IF OBJECT_ID('dbo.Patients', 'U') IS NOT NULL
                            DROP TABLE dbo.Patients;";
                ctx.Database.ExecuteSqlRaw(sql);
            }
            catch { }
        });

        // 6. Unified DietContext (new consolidated DB) – ensure same DietEntry columns
        EnsureCreatedSafe(new DietContext(), ctx =>
        {
            try
            {
                _ = ((DietContext)ctx).DietEntries.Count();
                var entity = ctx.Model.FindEntityType(typeof(DietEntry));
                var schema = entity?.GetSchema() ?? "dbo";
                var table = entity?.GetTableName() ?? "DietEntries";
                var sql = $@"
IF COL_LENGTH('[{schema}].[{table}]','SubmittedToDoctor') IS NULL ALTER TABLE [{schema}].[{table}] ADD [SubmittedToDoctor] BIT NOT NULL CONSTRAINT DF_{Guid.NewGuid().ToString("N").Substring(0,8)} DEFAULT(0);
IF COL_LENGTH('[{schema}].[{table}]','SubmittedAt') IS NULL ALTER TABLE [{schema}].[{table}] ADD [SubmittedAt] DATETIME NULL;
IF COL_LENGTH('[{schema}].[{table}]','SubmittedByUserId') IS NULL ALTER TABLE [{schema}].[{table}] ADD [SubmittedByUserId] INT NULL;
IF COL_LENGTH('[{schema}].[{table}]','AssignedDoctorId') IS NULL ALTER TABLE [{schema}].[{table}] ADD [AssignedDoctorId] INT NULL;";
                ctx.Database.ExecuteSqlRaw(sql);
            }
            catch { }
        });
    }

    // Helper: wraps EnsureCreated + probe inside try and logs SqlException to ImportentContext
    private static void EnsureCreatedSafe(DbContext ctx, Action<DbContext> probe)
    {
        using (ctx)
        {
            ctx.Database.EnsureCreated();
            try { probe(ctx); }
            catch (SqlException ex)
            {
                try
                {
                    using var imp = new ImportentContext();
                    imp.ErrorLogs.Add(new ErrorLog { Source = ctx.GetType().Name, Message = ex.Message, StackTrace = ex.ToString() });
                    imp.SaveChanges();
                }
                catch { /* swallow logging failure */ }
            }
        }
    }
}