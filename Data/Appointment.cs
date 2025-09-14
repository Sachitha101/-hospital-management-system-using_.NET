// Topic Tags: Architecture+Domain Logic; Data+Migrations
// Role: Schedules a patient encounter (future or past) with status + reason + reminder tracking.
// WALKTHROUGH SUMMARY:
// - StartsAt: single DateTime (no timezone conversion logic in demo; production would normalize UTC).
// - Status: enum AppointmentStatus (Pending/Confirmed/Completed etc.).
// - ReminderSentAt: nullable timestamp used by ReminderScheduler to avoid duplicate reminders.
// - PatientId: FK to Patient (index configured for efficient daily queries).
// - Reason: optional text (MaxLength attribute drives column length).

using System.ComponentModel.DataAnnotations;

namespace Win_Forms_App.Data;

public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    public DateTime StartsAt { get; set; } // scheduled start

    [MaxLength(200)]
    public string? Reason { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    // Reminder workflow (null => not sent yet)
    public DateTime? ReminderSentAt { get; set; }
}
