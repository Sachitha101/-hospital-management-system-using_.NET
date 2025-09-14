using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class PrescriptionForm : Form
{
    private readonly PatientsContext _db;
    private readonly Patient _patient;

    private TextBox _drug = new() { Width = 320 };
    private TextBox _dosage = new() { Width = 200 };
    private TextBox _frequency = new() { Width = 200 };
    private TextBox _notes = new() { Multiline = true, Height = 140, Width = 520, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
    private Button _btnSave = new() { Text = "Save" };
    private Button _btnCancel = new() { Text = "Cancel", DialogResult = DialogResult.Cancel };

    public PrescriptionForm(PatientsContext db, Patient patient)
    {
        _db = db; _patient = patient;
        Text = $"Prescription - {patient.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(760, 520);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); 
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(new Label { Text = "Drug Name", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 0);
        layout.Controls.Add(_drug, 1, 0);

        layout.Controls.Add(new Label { Text = "Dosage", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 1);
        layout.Controls.Add(_dosage, 1, 1);

        layout.Controls.Add(new Label { Text = "Frequency", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 2);
        layout.Controls.Add(_frequency, 1, 2);

        layout.Controls.Add(new Label { Text = "Notes", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 3);
        _notes.Dock = DockStyle.Fill;
        layout.Controls.Add(_notes, 1, 3);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        bottom.Controls.Add(_btnSave);
        bottom.Controls.Add(_btnCancel);
        layout.Controls.Add(bottom, 0, 4); layout.SetColumnSpan(bottom, 2);

        Controls.Add(layout);

        // Automation: default button, validation, theme
        AcceptButton = _btnSave; CancelButton = _btnCancel;
        _btnSave.Enabled = false;
        _drug.TextChanged += (_, __) => _btnSave.Enabled = !string.IsNullOrWhiteSpace(_drug.Text);

        _btnSave.Click += (_, __) => Save();

        UiTheme.Apply(this);
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_drug.Text))
        {
            MessageBox.Show(this, "Enter drug name", "Prescription", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var pr = new Prescription
        {
            PatientId = _patient.Id,
            Date = DateOnly.FromDateTime(DateTime.Today),
            DrugName = _drug.Text,
            Dosage = _dosage.Text,
            Frequency = _frequency.Text,
            Notes = _notes.Text
        };
        _db.Prescriptions.Add(pr);
        _db.SaveChanges();
        MessageBox.Show(this, "Prescription saved", "Prescription", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Close();
    }
}
