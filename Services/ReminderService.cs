using System;
using System.Linq;
using System.Net.Mail;
using System.Windows.Forms;
using Win_Forms_App.Data;

// Topic Tags: Architecture+Domain Logic; Docs+Onboarding
// Role: Outbound reminder dispatch abstraction (currently stub logging only for email/SMS).
// WALKTHROUGH SUMMARY:
// - Static service (no state) providing SendAppointmentReminder method.
// - Inputs: Appointment + optional email / phone; fails silently (demo tolerance over reliability).
// - Extension point: Replace Debug.WriteLine with real SMTP / SMS provider API calls.
// - Encapsulation: UI callers unaware of transport details.
// - Future: queueing + retry policies + user notification preferences.

namespace Win_Forms_App.Services
{
    // Simple stub for reminders. Replace with real email/SMS providers in production.
    public static class ReminderService
    {
        public static void SendAppointmentReminder(Appointment appt, string? email, string? phone)
        {
            try
            {
                // EMAIL STUB (logs only)
                if (!string.IsNullOrWhiteSpace(email))
                {
                    System.Diagnostics.Debug.WriteLine($"[Email] To: {email} — Appointment at {appt.StartsAt}");
                }
                // SMS STUB (logs only)
                if (!string.IsNullOrWhiteSpace(phone))
                {
                    System.Diagnostics.Debug.WriteLine($"[SMS] To: {phone} — Appointment at {appt.StartsAt}");
                }
            }
            catch { /* swallow: best-effort */ }
        }
    }
}
