// Topic Tags: Data+Migrations; Architecture+Domain Logic
// Role: Represents a single-day diet intake submission (nurse captured). Core aggregate root for DietEntryItems.
// WALKTHROUGH SUMMARY:
// - POCO Entity: Simple CLR class consumed by EF Core (DbSet<DietEntry> in contexts).
// - Navigation: Patient (many DietEntries per Patient) + Items collection (composition, cascade configured in context).
// - DateOnly: Uses DateOnly to model day-specific intake (time component irrelevant, improves clarity).
// - Workflow Flags: SubmittedToDoctor + SubmittedAt + SubmittedByUserId + AssignedDoctorId support review pipeline.
// - EF Conventions: Id as PK, PatientId / DietEntryId FK conventions reduce explicit configuration.

namespace Win_Forms_App.Data;

public class DietEntry
{
    public int Id { get; set; } // Primary key
    public int PatientId { get; set; } // FK to Patient
    public Patient? Patient { get; set; } // Navigation (optional loaded)
    public DateOnly Date { get; set; } // Day of intake
    public ICollection<DietEntryItem> Items { get; set; } = new List<DietEntryItem>(); // Child items (meals/foods)

    // Nurse workflow submission flags
    public bool SubmittedToDoctor { get; set; } // True => awaiting doctor review
    public DateTime? SubmittedAt { get; set; }
    public int? SubmittedByUserId { get; set; }

    // Optional triage / ownership assignment for doctor's queue filtering
    public int? AssignedDoctorId { get; set; }
}
