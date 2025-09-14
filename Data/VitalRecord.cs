// Topic Tags: Architecture+Domain Logic; QA+Performance
// Role: Captures a timestamped set of patient vitals (temperature, heart rate, blood pressure, weight, notes).
// WALKTHROUGH SUMMARY:
// - Immutable historical entries (no soft delete logic here) – appended over time.
// - RecordedAt DateTime (UTC vs local not enforced; demo stores local Now).
// - PatientId foreign key (index configured in DietContext for query performance).
// - Additional vitals can be added (SpO2, respiration) with non-breaking schema changes.

namespace Win_Forms_App.Data;

public class VitalRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    public DateTime RecordedAt { get; set; }

    public double TemperatureC { get; set; } // Celsius
    public int HeartRate { get; set; }       // bpm
    public int Systolic { get; set; }        // mmHg
    public int Diastolic { get; set; }       // mmHg
    public double WeightKg { get; set; }
    public string? Notes { get; set; }
}
