using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Win_Forms_App.Data;

namespace Win_Forms_App;

public class PatientDietHealthView : Form
{
    private readonly DietContext _db;
    private readonly Patient _patient;

    private ListView _dietList = new() { View = View.Details, FullRowSelect = true, Width = 720, Height = 280 };
    private ListView _vitalsList = new() { View = View.Details, FullRowSelect = true, Width = 720, Height = 240 };

    public PatientDietHealthView(DietContext db, Patient patient)
    {
        _db = db; _patient = patient;
        Text = $"Diet & Health - {patient.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(900, 680);

        _dietList.Columns.Add("Date", 120);
        _dietList.Columns.Add("Items", 560);

        _vitalsList.Columns.Add("Time", 160);
        _vitalsList.Columns.Add("Temp C", 100);
        _vitalsList.Columns.Add("HR", 100);
        _vitalsList.Columns.Add("BP", 120);
        _vitalsList.Columns.Add("Weight", 120);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        layout.Controls.Add(new Label { Text = "Diet Entries", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 0);
        _dietList.Dock = DockStyle.Fill;
        layout.Controls.Add(_dietList, 0, 1);
        layout.Controls.Add(new Label { Text = "Vitals", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 2);
        _vitalsList.Dock = DockStyle.Fill;
        layout.Controls.Add(_vitalsList, 0, 3);

        Controls.Add(layout);
        Load += (_, __) => Populate();
        UI.UiTheme.Apply(this);
    }

    private void Populate()
    {
        try
        {
            var entries = _db.DietEntries
                .Include(e => e.Items)
                .ThenInclude(i => i.FoodItem)
                .Where(e => e.PatientId == _patient.Id)
                .OrderByDescending(e => e.Date)
                .ToList();

            _dietList.Items.Clear();
            foreach (var e in entries)
            {
                var itemsStr = string.Join(", ", e.Items.Select(i => (i.FoodItem != null ? i.FoodItem.Name : ("Food #" + i.FoodItemId)) + " x" + i.Portion));
                _dietList.Items.Add(new ListViewItem(new[] { e.Date.ToString(), itemsStr }));
            }

            var vitals = _db.VitalRecords
                .Where(v => v.PatientId == _patient.Id)
                .OrderByDescending(v => v.RecordedAt)
                .Take(100)
                .ToList();
            _vitalsList.Items.Clear();
            foreach (var v in vitals)
                _vitalsList.Items.Add(new ListViewItem(new[]
                {
                    v.RecordedAt.ToString("yyyy-MM-dd HH:mm"),
                    v.TemperatureC.ToString("F1"),
                    v.HeartRate.ToString(),
                    $"{v.Systolic}/{v.Diastolic}",
                    v.WeightKg.ToString("F1")
                }));
        }
        catch (System.Exception ex)
        {
            MessageBox.Show(this, $"Unable to load data.\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }
}
