// Topic Tags: Data+Migrations; Architecture+Domain Logic
// Role: Core patient demographic record – referenced by most clinical entities.
// WALKTHROUGH SUMMARY:
// - Minimal demographic fields kept intentionally small (extend with address, contact, etc. later).
// - Id primary key, Name required (configured in DietContext OnModelCreating with max length & required).
// - Navigations exist in other entities (Appointments, VitalRecords, Prescriptions, MealPlans, DietEntries).
// - Value types: Age simple int (not derived) for demo; in production use DOB => computed age.

namespace Win_Forms_App.Data;

public class Patient
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Gender { get; set; } = string.Empty; // Simple string vs enum for localization flexibility
    public string Condition { get; set; } = string.Empty; // Primary condition label (demo simplification)
}
