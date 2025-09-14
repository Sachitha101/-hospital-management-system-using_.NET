using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class PatientAppointmentForm : Form
{
    private readonly PatientsContext _db = new();

    private ComboBox _cmbPatient = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
    private DateTimePicker _date = new() { Value = DateTime.Now.AddHours(2), Format = DateTimePickerFormat.Custom, CustomFormat = "dddd,  MMMM dd,  yyyy  HH:mm" };
    private TextBox _txtReason = new() { Width = 460 };
    private Button _btnBook = new() { Text = "Book Appointment", Tag = "primary" };

    public PatientAppointmentForm()
    {
        Text = "Book Appointment";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; MinimumSize = new Size(600, 260);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = "Patient", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 0);
        layout.Controls.Add(_cmbPatient, 1, 0);
        layout.Controls.Add(new Label { Text = "Date  Time", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 1);
        layout.Controls.Add(_date, 1, 1);
        layout.Controls.Add(new Label { Text = "Reason", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 2);
        layout.Controls.Add(_txtReason, 1, 2);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(4), Margin = new Padding(0, 8, 0, 0) };
        _btnBook.Padding = new Padding(8, 6, 8, 6);
        bottom.Controls.Add(_btnBook);
        layout.Controls.Add(bottom, 0, 3); layout.SetColumnSpan(bottom, 2);

        Controls.Add(layout);

        Load += (_, __) => Init();
        _btnBook.Click += (_, __) => Book();

        UiTheme.Apply(this);
    }

    private void Init()
    {
        _db.Database.EnsureCreated();
        _cmbPatient.DisplayMember = nameof(Patient.Name);
        _cmbPatient.ValueMember = nameof(Patient.Id);
        _cmbPatient.DataSource = _db.Patients.OrderBy(p => p.Name).ToList();
    }

    private void Book()
    {
        if (_cmbPatient.SelectedItem is not Patient p)
        {
            MessageBox.Show(this, "Select a patient", "Appointments", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _db.Appointments.Add(new Appointment
        {
            PatientId = p.Id,
            StartsAt = _date.Value,
            Reason = _txtReason.Text,
            Status = AppointmentStatus.Confirmed
        });
        _db.SaveChanges();
        MessageBox.Show(this, "Appointment booked", "Appointments", MessageBoxButtons.OK, MessageBoxIcon.Information);
        DialogResult = DialogResult.OK; // signal success so dashboard can refresh counters
        Close();
    }
}
