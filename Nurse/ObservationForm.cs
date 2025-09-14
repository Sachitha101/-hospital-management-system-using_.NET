using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class ObservationForm : Form
{
    private readonly PatientsContext _db = new();
    private readonly Patient _patient;

    private DateTimePicker _time = new() { Value = DateTime.Now, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm" };
    private TextBox _text = new() { Multiline = true, Height = 160, Width = 540, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
    private Button _btnSave = new() { Text = "Save" };
    private Button _btnCancel = new() { Text = "Cancel", DialogResult = DialogResult.Cancel };

    public ObservationForm(PatientsContext db, Patient patient)
    {
        _db = db; _patient = patient;
        Text = $"Observation - {patient.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(720, 420);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = "Time", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 0);
        layout.Controls.Add(_time, 1, 0);

        layout.Controls.Add(new Label { Text = "Observation", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 1);
        _text.Dock = DockStyle.Fill; layout.Controls.Add(_text, 1, 1);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        bottom.Controls.Add(_btnSave); bottom.Controls.Add(_btnCancel);
        layout.Controls.Add(bottom, 0, 2); layout.SetColumnSpan(bottom, 2);

        Controls.Add(layout);

        AcceptButton = _btnSave; CancelButton = _btnCancel;
        _btnSave.Enabled = false;
        _text.TextChanged += (_, __) => _btnSave.Enabled = !string.IsNullOrWhiteSpace(_text.Text);

        _btnSave.Click += (_, __) => Save();

        UiTheme.Apply(this);
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_text.Text))
        {
            MessageBox.Show(this, "Enter observation", "Observation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var o = new Observation { PatientId = _patient.Id, ObservedAt = _time.Value, Text = _text.Text };
        _db.Observations.Add(o);
        _db.SaveChanges();
        MessageBox.Show(this, "Observation saved", "Observation", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Close();
    }
}
