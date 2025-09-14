// Topic Tags: Architecture+Domain Logic; QA+Performance
// Role: Aggregates multi-source clinical timeline (appointments, vitals, prescriptions) for quick contextual review.
// WALKTHROUGH SUMMARY:
// - UserControl encapsulation (can be embedded in multiple parent Forms).
// - Multiple DbContexts (_db, _mdb) queried with LINQ; results merged into in-memory list then sorted.
// - Relative time formatter (humanized timestamps) using simple thresholds.
// - ListView incremental population with color-coding per event type.
// - Record type (private record Hist) used for lightweight aggregation.

using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using Win_Forms_App.Data;

namespace Win_Forms_App.Shared
{
    public sealed class MedicalHistoryPanel : UserControl
    {
        private readonly PatientsContext _db = new();      // vitals / appointments / prescriptions etc.
        private readonly MedicalContext _mdb = new();       // shared domain history (admin added entries)
        private readonly ListView _lv = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };

        public int? PatientId { get; private set; }

        public MedicalHistoryPanel()
        {
            Dock = DockStyle.Fill;
            _lv.Columns.Add("When", 160);
            _lv.Columns.Add("Type", 140);
            _lv.Columns.Add("Info", 520);
            _lv.HideSelection = false; // keep highlight when losing focus
            Controls.Add(_lv);
        }

        // Simple relative time helper (no external library) – prioritizes brevity
        private static string Relative(DateTime dt)
        {
            var now = DateTime.Now; var span = now - dt;
            if (span.TotalSeconds < 60) return "just now";
            if (span.TotalMinutes < 60) return Math.Floor(span.TotalMinutes) + " min ago";
            if (span.TotalHours < 24) return Math.Floor(span.TotalHours) + " h ago";
            if (span.TotalDays < 7) return Math.Floor(span.TotalDays) + " d ago";
            if (span.TotalDays < 31) return Math.Floor(span.TotalDays / 7) + " wk ago";
            return dt.ToString("yyyy-MM-dd");
        }

        private record Hist(DateTime When, string Type, string Info); // local immutable DTO

        // Public API: load timeline for patient (idempotent rebuild each call)
        public void LoadFor(int patientId)
        {
            PatientId = patientId;
            _lv.BeginUpdate(); _lv.Items.Clear();
            var list = new List<Hist>();

            // Shared admin entries
            var shared = _mdb.SharedMedicalHistory.Where(e => e.PatientId == patientId).OrderByDescending(e => e.When).Take(400).AsEnumerable();
            foreach (var s in shared) list.Add(new Hist(s.When.ToLocalTime(), s.Type, s.Info));

            // Vitals (recent physiological data)
            foreach (var v in _db.VitalRecords.Where(v => v.PatientId == patientId).OrderByDescending(v => v.RecordedAt).Take(200))
                list.Add(new Hist(v.RecordedAt, "Vitals", $"Temp {v.TemperatureC:F1}°C · HR {v.HeartRate} · BP {v.Systolic}/{v.Diastolic} mmHg"));

            // Observations (nurse / doctor notes)
            foreach (var o in _db.Observations.Where(o => o.PatientId == patientId).OrderByDescending(o => o.ObservedAt).Take(200))
            {
                var text = string.IsNullOrWhiteSpace(o.Text) ? "(no details)" : o.Text; if (text.Length > 140) text = text[..137] + "...";
                list.Add(new Hist(o.ObservedAt, "Observation", text));
            }

            // Prescriptions
            foreach (var r in _db.Prescriptions.Where(r => r.PatientId == patientId).OrderByDescending(r => r.Date).Take(200))
            {
                var info = r.DrugName + (string.IsNullOrWhiteSpace(r.Dosage) ? string.Empty : (" · " + r.Dosage));
                list.Add(new Hist(r.Date.ToDateTime(TimeOnly.MinValue), "Treatment", info));
            }

            // Appointments (past vs future classification)
            foreach (var a in _db.Appointments.Where(a => a.PatientId == patientId).OrderByDescending(a => a.StartsAt).Take(200))
            {
                var type = a.Status == AppointmentStatus.Completed ? "Consultation" : (a.StartsAt > DateTime.Now ? "Follow-up" : "Consultation");
                var info = a.StartsAt.ToString("yyyy-MM-dd HH:mm") + (string.IsNullOrWhiteSpace(a.Reason) ? string.Empty : (" · " + a.Reason));
                list.Add(new Hist(a.StartsAt, type, info));
            }

            // Unified ordering (descending chronology) with type coloring
            foreach (var h in list.OrderByDescending(x => x.When).Take(600))
            {
                var lvi = new ListViewItem(new[] { Relative(h.When), h.Type, h.Info });
                lvi.ForeColor = h.Type switch
                {
                    "Treatment" => Color.MediumPurple,
                    "Vitals" => Color.Teal,
                    "Observation" => Color.SteelBlue,
                    "Consultation" => Color.DarkGoldenrod,
                    "Follow-up" => Color.DarkOrange,
                    "Diagnosis" => Color.OrangeRed,
                    _ => ForeColor
                };
                _lv.Items.Add(lvi);
            }
            _lv.EndUpdate();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { try { _db.Dispose(); _mdb.Dispose(); } catch { } }
        }
    }
}
