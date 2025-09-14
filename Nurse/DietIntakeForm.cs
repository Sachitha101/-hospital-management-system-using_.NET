using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App.Nurse
{
    public sealed class DietIntakeForm : Form
    {
        private readonly DietContext _db = new();

        private ComboBox _patient = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        private DateTimePicker _date = new() { Format = DateTimePickerFormat.Short };
        private ComboBox _food = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        private NumericUpDown _portion = new() { DecimalPlaces = 1, Increment = 0.5M, Minimum = 0.5M, Maximum = 20, Value = 1M };
        private Button _btnAdd = new() { Text = "Add", Tag = "primary" };
        private Button _btnRemove = new() { Text = "Remove" };
        private Button _btnSave = new() { Text = "Save", Tag = "primary" };
        private Button _btnSubmit = new() { Text = "Submit to Doctor" };

        private ListView _lv = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
        private Label _lblTotals = new() { AutoSize = true };

        private NumericUpDown _targetCalories = new() { Minimum = 0, Maximum = 10000, Increment = 50, Value = 2000 };
        private NumericUpDown _targetProtein = new() { Minimum = 0, Maximum = 1000, Increment = 5, Value = 75 };
        private NumericUpDown _targetCarbs = new() { Minimum = 0, Maximum = 1000, Increment = 5, Value = 250 };
        private NumericUpDown _targetFat = new() { Minimum = 0, Maximum = 500, Increment = 5, Value = 70 };

        public DietIntakeForm(int? preselectPatientId = null)
        {
            Text = "Diet Intake";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Nirmala UI", 10.5f);
            MinimumSize = new Size(840, 580);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Top filters
            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            bar.Controls.Add(new Label { Text = "Patient:", AutoSize = true, Margin = new Padding(0,8,8,8) }); bar.Controls.Add(_patient);
            bar.Controls.Add(new Label { Text = "Date:", AutoSize = true, Margin = new Padding(16,8,8,8) }); bar.Controls.Add(_date);
            root.Controls.Add(bar, 0, 0);

            // Add row
            var addRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            addRow.Controls.Add(new Label { Text = "Food:", AutoSize = true, Margin = new Padding(0,8,8,8) }); addRow.Controls.Add(_food);
            addRow.Controls.Add(new Label { Text = "Portion:", AutoSize = true, Margin = new Padding(16,8,8,8) }); addRow.Controls.Add(_portion);
            addRow.Controls.Add(_btnAdd); addRow.Controls.Add(_btnRemove);
            root.Controls.Add(addRow, 0, 1);

            // Targets
            InitTargetsRow(root);

            // List
            _lv.Columns.Add("Food", 280); _lv.Columns.Add("Portion", 120); _lv.Columns.Add("Calories", 100); _lv.Columns.Add("Protein", 100); _lv.Columns.Add("Carbs", 80); _lv.Columns.Add("Fat", 80);
            root.Controls.Add(_lv, 0, 2);

            // Bottom
            var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            bottom.Controls.Add(_lblTotals, 0, 0);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            actions.Controls.Add(_btnSubmit); actions.Controls.Add(_btnSave);
            bottom.Controls.Add(actions, 1, 0);
            root.Controls.Add(bottom, 0, 3);

            Controls.Add(root);

            Load += (_, __) => Init(preselectPatientId);
            _patient.SelectedIndexChanged += (_, __) => LoadEntry();
            _date.ValueChanged += (_, __) => LoadEntry();
            _btnAdd.Click += (_, __) => AddSelected();
            _btnRemove.Click += (_, __) => RemoveSelected();
            _btnSave.Click += (_, __) => Save();
            _btnSubmit.Click += (_, __) => Submit();

            UiTheme.Apply(this);
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            // Each time form gains focus, resync new patients added elsewhere
            RefreshPatientList();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _db.Dispose();
        }

        private void EnsurePatientsSeeded()
        {
            if (_db.Patients.Any()) return;
            SyncPatientsFromLegacy();
        }

        // NEW: sync any patients created in main PatientsContext but not inside DietContext yet.
        private void SyncPatientsFromLegacy()
        {
            try
            {
                using var legacy = new PatientsContext();
                var existing = _db.Patients.Select(p => new { p.Name, p.Age, p.Gender }).ToList();
                foreach (var lp in legacy.Patients.AsNoTracking().ToList())
                {
                    bool exists = existing.Any(e => e.Name == lp.Name && e.Age == lp.Age && e.Gender == lp.Gender);
                    if (!exists)
                    {
                        _db.Patients.Add(new Patient
                        {
                            Name = lp.Name,
                            Age = lp.Age,
                            Gender = lp.Gender,
                            Condition = lp.Condition
                        });
                    }
                }
                _db.SaveChanges();
            }
            catch { }
        }

        private void RefreshPatientList()
        {
            var selId = (_patient.SelectedItem as Patient)?.Id;
            SyncPatientsFromLegacy();
            var data = _db.Patients.OrderBy(p => p.Name).ToList();
            _patient.DataSource = data;
            if (selId != null)
            {
                for (int i = 0; i < _patient.Items.Count; i++)
                {
                    if (((Patient)_patient.Items[i]).Id == selId) { _patient.SelectedIndex = i; break; }
                }
            }
        }

        private void Init(int? preselectPatientId)
        {
            EnsurePatientsSeeded();
            _patient.DisplayMember = nameof(Patient.Name);
            _patient.ValueMember = nameof(Patient.Id);
            RefreshPatientList();
            if (preselectPatientId.HasValue)
            {
                var idx = -1; for (int i = 0; i < _patient.Items.Count; i++) if (((Patient)_patient.Items[i]).Id == preselectPatientId.Value) { idx = i; break; }
                if (idx >= 0) _patient.SelectedIndex = idx;
            }
            _food.DisplayMember = nameof(FoodItem.Name);
            _food.ValueMember = nameof(FoodItem.Id);
            _food.DataSource = _db.FoodItems.OrderBy(f => f.Name).ToList();
            _date.Value = DateTime.Today;
            LoadEntry();
        }

        private void LoadEntry()
        {
            _lv.Items.Clear();
            _lblTotals.Text = string.Empty;
            if (_patient.SelectedItem is not Patient p) return;
            var day = DateOnly.FromDateTime(_date.Value.Date);
            var entry = _db.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == day);
            if (entry == null) { _btnSubmit.Enabled = false; return; }

            foreach (var it in _db.DietEntryItems.Where(x => x.DietEntryId == entry.Id).ToList())
            {
                var food = _db.FoodItems.FirstOrDefault(f => f.Id == it.FoodItemId);
                AddRow(it.FoodItemId, food, it.Portion);
            }
            _btnSubmit.Enabled = !entry.SubmittedToDoctor;
            RefreshTotals();
        }

        private void AddSelected()
        {
            if (_food.SelectedItem is not FoodItem food) { MessageBox.Show(this, "Select a food item", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var portion = (double)_portion.Value;
            AddRow(food.Id, food, portion);
            RefreshTotals();
        }

        private void AddRow(int foodId, FoodItem? food, double portion)
        {
            var name = food?.Name ?? ($"Food #{foodId} (deleted)");
            double cals = (food?.Calories ?? 0) * portion;
            double prot = (food?.Protein ?? 0) * portion;
            double carbs = (food?.Carbs ?? 0) * portion;
            double fat = (food?.Fat ?? 0) * portion;
            var item = new ListViewItem(new[] { name, portion.ToString("F1"), cals.ToString("F0"), prot.ToString("F1"), carbs.ToString("F1"), fat.ToString("F1") })
            { Tag = new Tuple<int, double>(foodId, portion) };
            _lv.Items.Add(item);
        }

        private void RemoveSelected()
        {
            if (_lv.SelectedItems.Count > 0)
            {
                _lv.Items.Remove(_lv.SelectedItems[0]);
                RefreshTotals();
            }
        }

        private void InitTargetsRow(TableLayoutPanel root)
        {
            var row = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            row.Controls.Add(new Label { Text = "Targets:", AutoSize = true, Margin = new Padding(0,8,8,8) });
            row.Controls.Add(new Label { Text = "kcal", AutoSize = true, Margin = new Padding(8,8,4,8) }); row.Controls.Add(_targetCalories);
            row.Controls.Add(new Label { Text = "P", AutoSize = true, Margin = new Padding(8,8,4,8) }); row.Controls.Add(_targetProtein);
            row.Controls.Add(new Label { Text = "C", AutoSize = true, Margin = new Padding(8,8,4,8) }); row.Controls.Add(_targetCarbs);
            row.Controls.Add(new Label { Text = "F", AutoSize = true, Margin = new Padding(8,8,4,8) }); row.Controls.Add(_targetFat);
            root.Controls.Add(row, 0, 1);
        }

        private void RefreshTotals()
        {
            double totalC = 0, totalP = 0, totalB = 0, totalF = 0;
            foreach (ListViewItem it in _lv.Items)
            {
                totalC += double.TryParse(it.SubItems[2].Text, out var x1) ? x1 : 0;
                totalP += double.TryParse(it.SubItems[3].Text, out var x2) ? x2 : 0;
                totalB += double.TryParse(it.SubItems[4].Text, out var x3) ? x3 : 0;
                totalF += double.TryParse(it.SubItems[5].Text, out var x4) ? x4 : 0;
            }
            Color c = UiTheme.Colors.Foreground;
            if (totalC > (double)_targetCalories.Value * 1.1) c = Color.OrangeRed;
            else if (totalC < (double)_targetCalories.Value * 0.8) c = Color.Goldenrod;
            _lblTotals.ForeColor = c;
            _lblTotals.Text = $"Totals • {totalC:F0} kcal • P {totalP:F1} • C {totalB:F1} • F {totalF:F1}";
        }

        private void Save()
        {
            if (_patient.SelectedItem is not Patient p) return;
            var day = DateOnly.FromDateTime(_date.Value.Date);
            var entry = _db.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == day);
            if (entry == null)
            {
                entry = new DietEntry { PatientId = p.Id, Date = day };
                _db.DietEntries.Add(entry); _db.SaveChanges();
            }
            foreach (var old in _db.DietEntryItems.Where(i => i.DietEntryId == entry.Id).ToList()) _db.DietEntryItems.Remove(old);
            foreach (ListViewItem it in _lv.Items)
            {
                var tag = (Tuple<int, double>)it.Tag;
                _db.DietEntryItems.Add(new DietEntryItem { DietEntryId = entry.Id, FoodItemId = tag.Item1, Portion = tag.Item2 });
            }
            entry.SubmittedToDoctor = false; entry.SubmittedAt = null; entry.SubmittedByUserId = null;
            _db.SaveChanges();
            _btnSubmit.Enabled = true;
            MessageBox.Show(this, "Saved.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Submit()
        {
            if (_patient.SelectedItem is not Patient p) return;
            var day = DateOnly.FromDateTime(_date.Value.Date);
            var entry = _db.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == day);
            if (entry == null) { MessageBox.Show(this, "Nothing to submit.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            entry.SubmittedToDoctor = true; entry.SubmittedAt = DateTime.Now; entry.SubmittedByUserId = 0;
            _db.SaveChanges();
            _btnSubmit.Enabled = false;
            MessageBox.Show(this, "Submitted to doctor.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
