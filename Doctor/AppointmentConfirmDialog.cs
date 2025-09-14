using System;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App.UI.DoctorViews
{
    public sealed class AppointmentConfirmDialog : Form
    {
        private readonly PatientsContext _ctx;
        private readonly Appointment _appt;
        private readonly Patient _patient;

        private bool _backedUp;

        private readonly Label _title = new() { Text = "Appointment Confirmation", AutoSize = true, Font = new Font("Segoe UI", 12f, FontStyle.Bold) };
        private readonly TableLayoutPanel _grid = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(0, 8, 0, 8) };
        private readonly ListView _recent = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
        private readonly Button _btnBackup = new() { Text = "Back up data", Width = 140 };
        private readonly Button _btnConfirm = new() { Text = "Confirm", Width = 120, Tag = "primary" };
        private readonly Button _btnCancel = new() { Text = "Cancel", Width = 120, DialogResult = DialogResult.Cancel };

        public AppointmentConfirmDialog(PatientsContext ctx, Appointment appt, Patient patient)
        {
            _ctx = ctx; _appt = appt; _patient = patient;
            Text = "Confirm Appointment";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Nirmala UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            MinimumSize = new Size(560, 420);

            // build grid rows
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddRow("Patient", _patient.Name);
            AddRow("Age", _patient.Age.ToString());
            AddRow("Gender", _patient.Gender);
            AddRow("Condition", _patient.Condition);
            AddRow("Appointment", _appt.StartsAt.ToString());
            AddRow("Status", _appt.Status.ToString());
            AddRow("Reason", _appt.Reason ?? "-");

            // recent activity list (appointments for this patient)
            _recent.Columns.Add("When", 160);
            _recent.Columns.Add("Status", 100);
            _recent.Columns.Add("Reason", 240);
            foreach (var a in _ctx.Appointments.Where(a => a.PatientId == _patient.Id).OrderByDescending(a => a.StartsAt).Take(8).ToList())
            {
                _recent.Items.Add(new ListViewItem(new[] { a.StartsAt.ToString(), a.Status.ToString(), a.Reason ?? "-" }));
            }

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(16) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(_title, 0, 0);
            layout.Controls.Add(_grid, 0, 1);
            layout.Controls.Add(_recent, 0, 2);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
            buttons.Controls.Add(_btnConfirm);
            buttons.Controls.Add(_btnCancel);
            buttons.Controls.Add(_btnBackup);
            layout.Controls.Add(buttons, 0, 3);

            Controls.Add(layout);

            _btnBackup.Click += (_, __) => Backup();
            _btnConfirm.Click += (_, __) => Confirm();

            UiTheme.Apply(this);
        }

        private void AddRow(string label, string value)
        {
            int r = _grid.RowCount; _grid.RowStyles.Add(new RowStyle(SizeType.AutoSize)); _grid.RowCount++;
            _grid.Controls.Add(new Label { Text = label + ":", AutoSize = true, Margin = new Padding(0, 4, 8, 4) }, 0, r);
            _grid.Controls.Add(new Label { Text = value, AutoSize = true, Margin = new Padding(0, 4, 0, 4) }, 1, r);
        }

        private void Backup()
        {
            try
            {
                using var sfd = new SaveFileDialog { Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*", FileName = $"Patient_{_patient.Id}_backup.json" };
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                var export = new
                {
                    Patient = new { _patient.Id, _patient.Name, _patient.Age, _patient.Gender, _patient.Condition },
                    Appointment = new { _appt.Id, _appt.StartsAt, _appt.Status, _appt.Reason }
                };
                var json = JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(sfd.FileName, json);
                _backedUp = true;
                MessageBox.Show(this, "Backup saved.", "Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Backup failed: " + ex.Message, "Backup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Confirm()
        {
            if (!_backedUp)
            {
                MessageBox.Show(this, "You should back up the data", "Confirmation blocked", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                _appt.Status = AppointmentStatus.Confirmed;
                _ctx.SaveChanges();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error confirming: " + ex.Message, "Confirm", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
