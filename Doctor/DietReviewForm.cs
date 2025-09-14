// Doctor-side form: review daily nurse diet intake, add notes, confirm intake
// WALKTHROUGH: Demonstrates multi-context EF usage, filtering by DateOnly, ListView population, note logging workflow.
// Concepts: using disposal, LINQ FirstOrDefault/Where, composite UI via TableLayoutPanel, event-driven refresh, optimistic UI.

using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App.Doctor
{
    public sealed class DietReviewForm : Form
    {
        // Data access contexts (disposed in OnFormClosed) – direct instantiation (no DI)
        private readonly DietContext _db = new();
        private readonly LogContext _logCtx = new();
        private readonly int? _preselectPatientId; // optional patient to auto-select

        // UI widgets (kept as fields to allow event handlers to mutate)
        private ComboBox _patient = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 }; // patient list
        private DateTimePicker _date = new() { Format = DateTimePickerFormat.Short }; // day selector
        private ListView _lvIntake = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill }; // nurse intake items
        private Button _btnConfirm = new() { Text = "Confirm Intake", Tag = "primary" }; // doctor confirms review
        private Button _btnSaveNote = new() { Text = "Save Note", Width = 140 }; // add advisory note
        private TextBox _txtNote = new() { Multiline = true, Height = 90, Width = 600, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true }; // note input
        private ListView _lvNotes = new() { View = View.Details, FullRowSelect = true, Height = 140, Dock = DockStyle.Fill }; // previous notes

        public DietReviewForm(int? patientId = null)
        {
            _preselectPatientId = patientId;
            Text = "Diet Review";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Nirmala UI", 10.5f);
            MinimumSize = new Size(860, 640);

            // Layout grid (single column; row styles mixing AutoSize & Percent for adaptive sizing)
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

            // Patient + Date bar (FlowLayoutPanel for natural wrapping if resized)
            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            bar.Controls.Add(new Label { Text = "Patient:", AutoSize = true, Margin = new Padding(0,8,8,8) });
            bar.Controls.Add(_patient);
            bar.Controls.Add(new Label { Text = "Date:", AutoSize = true, Margin = new Padding(16,8,8,8) });
            bar.Controls.Add(_date);
            root.Controls.Add(bar, 0, 0);

            // Intake columns
            _lvIntake.Columns.Add("Item", 320);
            _lvIntake.Columns.Add("Portion", 120);
            root.Controls.Add(_lvIntake, 0, 1);

            // Note header + input area
            var noteBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            noteBar.Controls.Add(new Label { Text = "Doctor Note / Suggestions:", AutoSize = true, Margin = new Padding(0,8,8,4) });
            root.Controls.Add(noteBar, 0, 2);
            root.Controls.Add(_txtNote, 0, 3);

            // Historical notes (group box styled by theme Tag="surface")
            _lvNotes.Columns.Add("Created", 140);
            _lvNotes.Columns.Add("Doctor", 140);
            _lvNotes.Columns.Add("Note", 420);
            _lvNotes.Columns.Add("Applied", 80);
            var notesBox = new GroupBox { Text = "Previous Notes", Dock = DockStyle.Fill, Tag = "surface" };
            notesBox.Controls.Add(_lvNotes);
            root.Controls.Add(notesBox, 0, 4);

            // Floating action buttons (bottom-right alignment via RightToLeft flow direction)
            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
            actions.Controls.Add(_btnConfirm);
            actions.Controls.Add(_btnSaveNote);
            root.Controls.Add(actions);

            Controls.Add(root);

            // Event wiring (lambda expressions) – central reactive behavior
            Load += (_, __) => Init();
            _patient.SelectedIndexChanged += (_, __) => { LoadIntake(); LoadNotes(); };
            _date.ValueChanged += (_, __) => { LoadIntake(); LoadNotes(); };
            _btnConfirm.Click += (_, __) => Confirm();
            _btnSaveNote.Click += (_, __) => SaveNote();

            UiTheme.Apply(this);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _db.Dispose();
            _logCtx.Dispose();
        }

        // Seed patients from legacy PatientsContext if none exist (development convenience)
        private void EnsurePatientsSeeded()
        {
            if (_db.Patients.Any()) return; // already present
            try
            {
                using var legacy = new PatientsContext();
                var list = legacy.Patients.AsNoTracking().ToList();
                foreach (var lp in list)
                    _db.Patients.Add(new Patient { Name = lp.Name, Age = lp.Age, Gender = lp.Gender, Condition = lp.Condition });
                if (list.Count > 0) _db.SaveChanges();
            }
            catch { /* fail-soft */ }
        }

        // Initial population (runs once on Load)
        private void Init()
        {
            EnsurePatientsSeeded();
            _patient.DisplayMember = nameof(Patient.Name);
            _patient.ValueMember = nameof(Patient.Id);
            _patient.DataSource = _db.Patients.OrderBy(p => p.Name).ToList();
            _date.Value = DateTime.Today;
            if (_preselectPatientId.HasValue)
            {
                for (int i = 0; i < _patient.Items.Count; i++)
                {
                    if (((Patient)_patient.Items[i]).Id == _preselectPatientId.Value) { _patient.SelectedIndex = i; break; }
                }
            }
            LoadIntake(); LoadNotes();
        }

        // Bind nurse-submitted intake items for selected day
        private void LoadIntake()
        {
            _lvIntake.Items.Clear();
            if (_patient.SelectedItem is not Patient p) return;
            var day = DateOnly.FromDateTime(_date.Value.Date);
            var entry = _db.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == day && d.SubmittedToDoctor);
            if (entry == null) { _btnConfirm.Enabled = false; return; }
            foreach (var it in _db.DietEntryItems.Where(x => x.DietEntryId == entry.Id).ToList())
            {
                var food = _db.FoodItems.FirstOrDefault(f => f.Id == it.FoodItemId);
                _lvIntake.Items.Add(new ListViewItem(new[] { food?.Name ?? ("Food #" + it.FoodItemId), it.Portion.ToString("F1") }));
            }
            _btnConfirm.Enabled = _lvIntake.Items.Count > 0;
        }

        // Adds a doctor advisory note for the day (simple required text validation)
        private void SaveNote()
        {
            if (_patient.SelectedItem is not Patient p) return;
            var text = _txtNote.Text.Trim(); if (string.IsNullOrWhiteSpace(text)) { MessageBox.Show(this, "Enter a note.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var day = DateOnly.FromDateTime(_date.Value.Date);
            var log = new DietReviewLog { PatientId = p.Id, Date = day, DoctorUserId = 1, DoctorName = "Doctor", Notes = text };
            _logCtx.DietReviewLogs.Add(log); _logCtx.SaveChanges(); _txtNote.Clear(); LoadNotes();
        }

        // Load previous notes for patient/day (ordered newest first)
        private void LoadNotes()
        {
            _lvNotes.Items.Clear(); if (_patient.SelectedItem is not Patient p) return; var day = DateOnly.FromDateTime(_date.Value.Date);
            foreach (var n in _logCtx.DietReviewLogs.Where(l => l.PatientId == p.Id && l.Date == day).OrderByDescending(l => l.CreatedAt).ToList())
                _lvNotes.Items.Add(new ListViewItem(new[] { n.CreatedAt.ToLocalTime().ToString("g"), n.DoctorName, n.Notes, n.Applied ? "Yes" : "No" }) { Tag = n });
        }

        // Confirm intake (marks entry as reviewed, toggles flag, applies latest note)
        private void Confirm()
        {
            if (_patient.SelectedItem is not Patient p) return; var day = DateOnly.FromDateTime(_date.Value.Date);
            var entry = _db.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == day && d.SubmittedToDoctor);
            if (entry == null) { MessageBox.Show(this, "Nothing to confirm.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            entry.SubmittedToDoctor = false; _db.SaveChanges();
            var latestNote = _logCtx.DietReviewLogs.Where(l => l.PatientId == p.Id && l.Date == day && !l.Applied).OrderByDescending(l => l.CreatedAt).FirstOrDefault();
            if (latestNote != null) { latestNote.Applied = true; latestNote.AppliedAt = DateTime.UtcNow; _logCtx.SaveChanges(); LoadNotes(); }
            MessageBox.Show(this, "Intake confirmed.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information); LoadIntake();
        }
    }
}
