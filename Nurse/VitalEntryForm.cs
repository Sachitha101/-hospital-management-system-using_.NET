// Vital entry dialog – nurse captures a snapshot of patient vitals + notes.
// WALKTHROUGH: Demonstrates data validation via control ranges, numeric inputs, EF persistence, simple tooltip usage.
// Concepts: constructor injection of PatientsContext + Patient, immediate SaveChanges, TableLayoutPanel form layout, Accept/Cancel buttons.

using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class VitalEntryForm : Form
{
    private readonly PatientsContext _db = new(); // context kept for dialog lifetime
    private readonly Patient _patient;            // target patient (aggregate root reference)

    // Input controls (fields so Save() can access values)
    private DateTimePicker _time = new() { Value = DateTime.Now, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm" };
    private NumericUpDown _temp = new() { DecimalPlaces = 1, Minimum = 30, Maximum = 45, Increment = 0.1M, Value = 36.5M };
    private NumericUpDown _hr = new() { Minimum = 30, Maximum = 200, Value = 80 };
    private NumericUpDown _sys = new() { Minimum = 50, Maximum = 250, Value = 110 };
    private NumericUpDown _dia = new() { Minimum = 30, Maximum = 200, Value = 70 };
    private NumericUpDown _weight = new() { DecimalPlaces = 1, Minimum = 20, Maximum = 300, Increment = 0.1M, Value = 70 };
    private TextBox _notes = new() { Multiline = true, Height = 140, Width = 520, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
    private Button _btnSave = new() { Text = "Save", Tag = "primary" };
    private Button _btnCancel = new() { Text = "Cancel", DialogResult = DialogResult.Cancel };

    public VitalEntryForm(PatientsContext db, Patient patient)
    {
        _db = db; _patient = patient;
        Text = $"Vitals - {patient.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimizeBox = MaximizeBox = false; FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(760, 560);

        // Grid layout (labels left, input right)
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 8 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // time
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // temp
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // hr
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // sys
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // dia
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // weight
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // notes
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // buttons

        layout.Controls.Add(new Label { Text = "Time", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 0); layout.Controls.Add(_time, 1, 0);
        layout.Controls.Add(new Label { Text = "Temperature (C)", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 1); layout.Controls.Add(_temp, 1, 1);
        layout.Controls.Add(new Label { Text = "Heart Rate (bpm)", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 2); layout.Controls.Add(_hr, 1, 2);
        layout.Controls.Add(new Label { Text = "Systolic (mmHg)", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 3); layout.Controls.Add(_sys, 1, 3);
        layout.Controls.Add(new Label { Text = "Diastolic (mmHg)", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 4); layout.Controls.Add(_dia, 1, 4);
        layout.Controls.Add(new Label { Text = "Weight (kg)", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 5); layout.Controls.Add(_weight, 1, 5);
        layout.Controls.Add(new Label { Text = "Notes", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 6); _notes.Dock = DockStyle.Fill; layout.Controls.Add(_notes, 1, 6);

        var bottom = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        bottom.Controls.Add(_btnSave); bottom.Controls.Add(_btnCancel);
        layout.Controls.Add(bottom, 0, 7); layout.SetColumnSpan(bottom, 2);
        Controls.Add(layout);

        AcceptButton = _btnSave; CancelButton = _btnCancel;

        // Tooltips provide unit hints (accessibility / clarity)
        var tips = new ToolTip();
        tips.SetToolTip(_temp, "Temperature in Celsius");
        tips.SetToolTip(_hr, "Beats per minute");
        tips.SetToolTip(_sys, "Systolic blood pressure (mmHg)");
        tips.SetToolTip(_dia, "Diastolic blood pressure (mmHg)");
        tips.SetToolTip(_weight, "Weight in kilograms");

        _btnSave.Click += (_, __) => Save();
        UiTheme.Apply(this);
    }

    private void Save()
    {
        var v = new VitalRecord
        {
            PatientId = _patient.Id,
            RecordedAt = _time.Value,
            TemperatureC = (double)_temp.Value,
            HeartRate = (int)_hr.Value,
            Systolic = (int)_sys.Value,
            Diastolic = (int)_dia.Value,
            WeightKg = (double)_weight.Value,
            Notes = _notes.Text
        };
        _db.VitalRecords.Add(v); _db.SaveChanges();
        MessageBox.Show(this, "Vitals saved", "Vitals", MessageBoxButtons.OK, MessageBoxIcon.Information); Close();
    }
}
