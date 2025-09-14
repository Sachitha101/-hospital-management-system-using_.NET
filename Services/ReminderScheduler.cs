using System.Linq;
using System.Timers;
using Win_Forms_App.Data;

// Topic Tags: Architecture+Domain Logic; Observability+Incidents
// Role: Lightweight scheduled reminder service orchestrating periodic domain checks (demo scope).
// WALKTHROUGH SUMMARY:
// - Static background component started from Program (fire-and-forget).
// - Timer every 60s queries upcoming appointments within next hour lacking ReminderSentAt.
// - For each match sends reminder (stub) then stamps ReminderSentAt to avoid duplicates.
// - Uses short-lived DbContext per tick (using statement) for thread safety.
// - Silent catch protects UI thread from background faults (trade-off: hidden errors).

namespace Win_Forms_App.Services
{
    // Very simple background scheduler checking upcoming appointments every minute
    public static class ReminderScheduler
    {
        private static System.Timers.Timer? _timer; // null until first Start
        public static void Start()
        {
            _timer ??= new System.Timers.Timer(60_000) { AutoReset = true };
            _timer.Elapsed += (_, __) => Tick();
            _timer.Start();
        }

        private static void Tick()
        {
            try
            {
                using var db = new PatientsContext();
                var now = DateTime.Now; var soon = now.AddMinutes(60);
                var appts = db.Appointments.Where(a => a.StartsAt > now && a.StartsAt <= soon && a.ReminderSentAt == null).ToList();
                foreach (var a in appts)
                {
                    Services.ReminderService.SendAppointmentReminder(a, email: null, phone: null); // stubbed contact
                    a.ReminderSentAt = DateTime.Now; // mark sent
                }
                if (appts.Count > 0) db.SaveChanges();
            }
            catch { /* swallow to keep scheduler alive */ }
        }
    }
}
