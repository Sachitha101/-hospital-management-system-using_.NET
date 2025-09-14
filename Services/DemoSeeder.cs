// Topic Tags: Data+Migrations; Docs+Onboarding
// Role: Development/demo data seeding utility to accelerate environment setup.

using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Win_Forms_App.Data;

namespace Win_Forms_App.Services
{
    public static class DemoSeeder
    {
        public static void LoadAll()
        {
            try
            {
                using var patients = new PatientsContext();
                patients.Database.EnsureCreated();
                if (!patients.Patients.Any())
                {
                    patients.Patients.AddRange(
                        new Patient { Name = "Kamal Perera", Age = 45, Gender = "M", Condition = "Diabetes" },
                        new Patient { Name = "Nimali Silva", Age = 32, Gender = "F", Condition = "Hypertension" },
                        new Patient { Name = "Sunethra Wijesinghe", Age = 51, Gender = "F", Condition = "Arthritis" }
                    );
                    patients.SaveChanges();
                }

                if (!patients.Appointments.Any())
                {
                    var list = patients.Patients.Take(3).ToList();
                    patients.Appointments.AddRange(
                        new Appointment { PatientId = list[0].Id, StartsAt = DateTime.Now.AddHours(2), Status = AppointmentStatus.Confirmed, Reason = "Checkup" },
                        new Appointment { PatientId = list[1].Id, StartsAt = DateTime.Now.AddHours(3), Status = AppointmentStatus.Pending, Reason = "Consultation" },
                        new Appointment { PatientId = list[2].Id, StartsAt = DateTime.Now.AddDays(1), Status = AppointmentStatus.Pending, Reason = "Follow-up" }
                    );
                    patients.SaveChanges();
                }

                if (!patients.VitalRecords.Any())
                {
                    foreach (var p in patients.Patients.Take(3).ToList())
                    {
                        patients.VitalRecords.Add(new VitalRecord
                        {
                            PatientId = p.Id,
                            RecordedAt = DateTime.Now.AddMinutes(-30),
                            TemperatureC = 36.8,
                            HeartRate = 78,
                            Systolic = 118,
                            Diastolic = 76,
                            WeightKg = 70
                        });
                    }
                    patients.SaveChanges();
                }
            }
            catch { }

            try
            {
                using var foods = new FoodsContext();
                foods.Database.EnsureCreated();
                if (!foods.FoodItems.Any())
                {
                    foods.FoodItems.AddRange(
                        new FoodItem { Name = "Red Rice", Calories = 110 },
                        new FoodItem { Name = "Gotukola Mallum", Calories = 45 },
                        new FoodItem { Name = "Papaya", Calories = 70 }
                    );
                    foods.SaveChanges();
                }
            }
            catch { }

            try
            {
                using var diet = new DietPlansContext();
                diet.Database.EnsureCreated();
                if (!diet.MealPlans.Any())
                {
                    using var patients = new PatientsContext();
                    var p = patients.Patients.FirstOrDefault(); if (p != null)
                    {
                        var plan = new MealPlan { PatientId = p.Id, Date = DateOnly.FromDateTime(DateTime.Today), Confirmed = true, ConfirmationMode = ConfirmationMode.System };
                        diet.MealPlans.Add(plan); diet.SaveChanges();
                        var fids = new FoodsContext().FoodItems.Take(3).Select(x => x.Id).ToList();
                        int i = 0; foreach (var id in fids)
                        {
                            diet.MealPlanItems.Add(new MealPlanItem { MealPlanId = plan.Id, FoodItemId = id, Portion = 1 + (i++ % 2), MealTime = "Lunch" });
                        }
                        diet.SaveChanges();
                    }
                }
            }
            catch { }
        }

        public static void ClearAll()
        {
            try
            {
                using var patients = new PatientsContext();
                patients.Appointments.RemoveRange(patients.Appointments);
                patients.VitalRecords.RemoveRange(patients.VitalRecords);
                patients.Prescriptions.RemoveRange(patients.Prescriptions);
                patients.Observations.RemoveRange(patients.Observations);
                patients.Patients.RemoveRange(patients.Patients);
                patients.SaveChanges();
            }
            catch { }

            try
            {
                using var diet = new DietPlansContext();
                diet.MealPlanItems.RemoveRange(diet.MealPlanItems);
                diet.MealPlans.RemoveRange(diet.MealPlans);
                diet.DietEntryItems.RemoveRange(diet.DietEntryItems);
                diet.DietEntries.RemoveRange(diet.DietEntries);
                diet.SaveChanges();
            }
            catch { }

            try
            {
                using var foods = new FoodsContext();
                foods.FoodItems.RemoveRange(foods.FoodItems);
                foods.SaveChanges();
            }
            catch { }
        }

        // NEW: clear only the Patients database (patients, vitals, observations, prescriptions, appointments)
        public static void ClearPatientsOnly()
        {
            try
            {
                using var patients = new PatientsContext();
                // delete in dependency order
                patients.Appointments.RemoveRange(patients.Appointments);
                patients.VitalRecords.RemoveRange(patients.VitalRecords);
                patients.Prescriptions.RemoveRange(patients.Prescriptions);
                patients.Observations.RemoveRange(patients.Observations);
                patients.Patients.RemoveRange(patients.Patients);
                patients.SaveChanges();

                // Optional: try to reseed identities to start from 1
                try
                {
                    patients.Database.ExecuteSqlRaw("DBCC CHECKIDENT ('Patients', RESEED, 0);");
                    patients.Database.ExecuteSqlRaw("DBCC CHECKIDENT ('Appointments', RESEED, 0);");
                    patients.Database.ExecuteSqlRaw("DBCC CHECKIDENT ('VitalRecords', RESEED, 0);");
                    patients.Database.ExecuteSqlRaw("DBCC CHECKIDENT ('Observations', RESEED, 0);");
                    patients.Database.ExecuteSqlRaw("DBCC CHECKIDENT ('Prescriptions', RESEED, 0);");
                }
                catch { }
            }
            catch { }
        }

        // NEW: clear patient-related data across all DBs (PatientsContext, DietPlansContext, DietContext)
        public static void ClearPatientsEverywhere()
        {
            // Legacy/main patients DB
            ClearPatientsOnly();

            // DietPlansContext (older diet DB)
            try
            {
                using var dietPlans = new DietPlansContext();
                dietPlans.MealPlanItems.RemoveRange(dietPlans.MealPlanItems);
                dietPlans.MealPlans.RemoveRange(dietPlans.MealPlans);
                dietPlans.DietEntryItems.RemoveRange(dietPlans.DietEntryItems);
                dietPlans.DietEntries.RemoveRange(dietPlans.DietEntries);
                dietPlans.SaveChanges();
            }
            catch { }

            // Unified DietContext (new consolidated DB)
            try
            {
                using var diet = new DietContext();
                diet.DietEntryItems.RemoveRange(diet.DietEntryItems);
                diet.DietEntries.RemoveRange(diet.DietEntries);
                diet.MealPlanItems.RemoveRange(diet.MealPlanItems);
                diet.MealPlans.RemoveRange(diet.MealPlans);
                diet.Prescriptions.RemoveRange(diet.Prescriptions);
                diet.VitalRecords.RemoveRange(diet.VitalRecords);
                diet.Observations.RemoveRange(diet.Observations);
                diet.Appointments.RemoveRange(diet.Appointments);
                diet.Patients.RemoveRange(diet.Patients);
                diet.SaveChanges();
            }
            catch { }
        }
    }
}
