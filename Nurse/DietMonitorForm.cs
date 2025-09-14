using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App.Nurse
{
    // Nurse-facing monitor: view collected intake + doctor notes for a patient/day and submit to doctor
    public sealed class DietMonitorForm : Form
    {
        private readonly DietContext _db = new();    // diet + food + patient data
        private readonly LogContext _logCtx = new(); // doctor review notes

        // UI controls
        private ComboBox _patient = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 }; // patient selector
        private DateTimePicker _date = new() { Format = DateTimePickerFormat.Short }; // day selector
        private ListView _lvIntake = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill }; // nurse logged intake items
        private ListView _lvNotes = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill }; // doctor notes list
        private Button _btnSubmit = new() { Text = "Submit to Doctor", Tag = "primary" }; // send intake for doctor review

        public DietMonitorForm()
        {
            Text = "Diet Monitor";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Nirmala UI", 10.5f);
            MinimumSize = new Size(840, 560);

            // Root layout (single column)
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));         // top bar
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 55));      // intake area
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 35));      // doctor notes area
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));         // submit button row

            // Top patient/date bar
            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            bar.Controls.Add(new Label { Text = "Patient:", AutoSize = true, Margin = new Padding(0,8,8,8) });
            bar.Controls.Add(_patient);
            bar.Controls.Add(new Label { Text = "Date:", AutoSize = true, Margin = new Padding(16,8,8,8) });
            bar.Controls.Add(_date);
            root.Controls.Add(bar, 0, 0);

            // Intake list container
            var intakeBox = new GroupBox { Text = "Nurse Intake Log", Dock = DockStyle.Fill, Tag = "surface" };
            _lvIntake.Columns.Add("Item", 300); _lvIntake.Columns.Add("Portion", 120);
            intakeBox.Controls.Add(_lvIntake);
            root.Controls.Add(intakeBox, 0, 1);

            // Doctor notes container
            var noteBox = new GroupBox { Text = "Doctor Notes", Dock = DockStyle.Fill, Tag = "surface" };
            _lvNotes.Columns.Add("Created", 140); _lvNotes.Columns.Add("Doctor", 140); _lvNotes.Columns.Add("Note", 420); _lvNotes.Columns.Add("Applied", 80);
            noteBox.Controls.Add(_lvNotes);
            root.Controls.Add(noteBox, 0, 2);

            // Submission button bottom
            root.Controls.Add(_btnSubmit, 0, 3);
            Controls.Add(root);

            // Event handlers
            Load += (_, __) => Init();
            _patient.SelectedIndexChanged += (_, __) => LoadData();
            _date.ValueChanged += (_, __) => LoadData();
            _btnSubmit.Click += (_, __) => Submit();

            UiTheme.Apply(this);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _db.Dispose(); _logCtx.Dispose();
        }

        // Ensure base patient set (migrated from old context if empty)
        private void EnsurePatientsSeeded()
        {
            if (_db.Patients.Any()) return;
            try
            {
                using var legacy = new PatientsContext();
                var list = legacy.Patients.AsNoTracking().ToList();
                foreach (var lp in list)
                {
                    _db.Patients.Add(new Patient { Name = lp.Name, Age = lp.Age, Gender = lp.Gender, Condition = lp.Condition });
                }
                if (list.Count > 0) _db.SaveChanges();
            }
            catch { }
        }

        // Initial form population
        private void Init()
        {
            EnsurePatientsSeeded();
            _patient.DisplayMember = nameof(Patient.Name);
            _patient.ValueMember = nameof(Patient.Id);
            _patient.DataSource = _db.Patients.OrderBy(p => p.Name).ToList();
            _date.Value = DateTime.Today;
            LoadData();
        }

        // Load nurse intake + doctor notes for selected patient/day
        private void LoadData()
        {
            _lvIntake.Items.Clear(); _lvNotes.Items.Clear();
            if (_patient.SelectedItem is not Patient p) return;
            var day = DateOnly.FromDateTime(_date.Value.Date);

            var entry = _db.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == day);
            if (entry != null)
            {
                foreach (var it in _db.DietEntryItems.Where(x => x.DietEntryId == entry.Id).ToList())
                {
                    var food = _db.FoodItems.FirstOrDefault(f => f.Id == it.FoodItemId);
                    _lvIntake.Items.Add(new ListViewItem(new[] { food?.Name ?? ("Food #" + it.FoodItemId), it.Portion.ToString("F1") }));
                }
                _btnSubmit.Enabled = !entry.SubmittedToDoctor; // disable if already submitted
            }
            else _btnSubmit.Enabled = false;

            // Doctor notes (latest first)
            foreach (var n in _logCtx.DietReviewLogs.Where(l => l.PatientId == p.Id && l.Date == day).OrderByDescending(l => l.CreatedAt).ToList())
            {
                _lvNotes.Items.Add(new ListViewItem(new[] { n.CreatedAt.ToLocalTime().ToString("g"), n.DoctorName, n.Notes, n.Applied ? "Yes" : "No" }) { Tag = n });
            }
        }

        // Submit intake to doctor (sets SubmittedToDoctor flag)
        private void Submit()
        {
            if (_patient.SelectedItem is not Patient p) return;
            var day = DateOnly.FromDateTime(_date.Value.Date);
            var entry = _db.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == day);
            if (entry == null) { MessageBox.Show(this, "No intake to submit.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            entry.SubmittedToDoctor = true; entry.SubmittedAt = DateTime.Now; entry.SubmittedByUserId = 0; // TODO: current user
            _db.SaveChanges(); _btnSubmit.Enabled = false; MessageBox.Show(this, "Submitted to doctor.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
