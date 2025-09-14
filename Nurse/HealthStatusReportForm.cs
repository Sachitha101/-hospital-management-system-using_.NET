using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Win_Forms_App.Data;
using Win_Forms_App.UI;
using Resources = Win_Forms_App.Resources;

namespace Win_Forms_App;

public class HealthStatusReportForm : Form
{
    private readonly DietContext _db;
    private readonly Patient _patient;

    private Label _status = new() { AutoSize = true, Font = new Font("Nirmala UI", 13f, FontStyle.Bold) };
    private Label _updated = new() { AutoSize = true, ForeColor = Color.DimGray };

    // Details area: use ListView for clear, structured information
    private ListView _details = new()
    {
        View = View.Details,
        FullRowSelect = true,
        GridLines = true,
        Width = 640,
        Height = 320
    };

    // Auto refresh timer (5 minutes)
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 5 * 60 * 1000 };
    private bool _isRefreshing;

    public HealthStatusReportForm(DietContext db, Patient patient)
    {
        _db = db; _patient = patient;
        Text = $"Health Status - {patient.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(820, 560);

        _details.Columns.Add("Metric", 200);
        _details.Columns.Add("Value", 180);
        _details.Columns.Add("Healthy Range", 220);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // status
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // updated
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // header
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // details expands
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // footer spacer

        layout.Controls.Add(_status, 0, 0);
        layout.Controls.Add(_updated, 0, 1);
        layout.Controls.Add(new Label { Text = Resources.Strings.DetailsLabel, AutoSize = true, Margin = new Padding(0, 8, 0, 8), Font = new Font(Font, FontStyle.Bold) }, 0, 2);
        _details.Dock = DockStyle.Fill;
        layout.Controls.Add(_details, 0, 3);
        Controls.Add(layout);

        Load += async (_, __) =>
        {
            await GenerateAsync();
            _timer.Tick += async (_, __) => await AutoRefreshAsync();
            _timer.Start();
        };
        FormClosed += (_, __) => { _timer.Stop(); _timer.Dispose(); };

        UiTheme.Apply(this);
    }

    private async Task AutoRefreshAsync()
    {
        if (_isRefreshing) return;
        _isRefreshing = true;
        try { await GenerateAsync(); }
        finally { _isRefreshing = false; }
    }

    private async Task GenerateAsync()
    {
        try
        {
            await _db.Database.EnsureCreatedAsync();

            var latestVitals = await _db.VitalRecords
                .Where(v => v.PatientId == _patient.Id)
                .OrderByDescending(v => v.RecordedAt)
                .FirstOrDefaultAsync();

            var today = DateOnly.FromDateTime(DateTime.Today);
            var todayDiet = await _db.DietEntries
                .Include(e => e.Items)
                .ThenInclude(i => i.FoodItem)
                .Where(e => e.PatientId == _patient.Id && e.Date == today)
                .ToListAsync();

            bool healthy = true;
            var t = HealthThresholds.Current;

            _details.BeginUpdate();
            _details.Items.Clear();

            if (latestVitals != null)
            {
                // Status determination by vitals
                if (latestVitals.TemperatureC < t.MinTempC || latestVitals.TemperatureC > t.MaxTempC) healthy = false;
                if (latestVitals.HeartRate < t.MinHeartRate || latestVitals.HeartRate > t.MaxHeartRate) healthy = false;
                if (latestVitals.Systolic < t.MinSystolic || latestVitals.Systolic > t.MaxSystolic) healthy = false;
                if (latestVitals.Diastolic < t.MinDiastolic || latestVitals.Diastolic > t.MaxDiastolic) healthy = false;

                _details.Items.Add(new ListViewItem(new[] { "Vitals Time", latestVitals.RecordedAt.ToString("yyyy-MM-dd HH:mm"), "-" }));
                _details.Items.Add(new ListViewItem(new[] { "Temperature (C)", latestVitals.TemperatureC.ToString("F1"), $"{t.MinTempC}-{t.MaxTempC}" }));
                _details.Items.Add(new ListViewItem(new[] { "Heart Rate (bpm)", latestVitals.HeartRate.ToString(), $"{t.MinHeartRate}-{t.MaxHeartRate}" }));
                _details.Items.Add(new ListViewItem(new[] { "Blood Pressure", $"{latestVitals.Systolic}/{latestVitals.Diastolic}", $"{t.MinSystolic}/{t.MinDiastolic}-{t.MaxSystolic}/{t.MaxDiastolic}" }));
                _details.Items.Add(new ListViewItem(new[] { "Weight (kg)", latestVitals.WeightKg.ToString("F1"), "-" }));
            }
            else
            {
                healthy = false;
                _details.Items.Add(new ListViewItem(new[] { Resources.Strings.NoVitals, "-", "-" }));
            }

            if (todayDiet.Any())
            {
                double cal = 0, pro = 0, carb = 0, fat = 0;
                foreach (var e in todayDiet)
                    foreach (var i in e.Items)
                    {
                        var fi = i.FoodItem; if (fi == null) continue;
                        cal += fi.Calories * i.Portion;
                        pro += fi.Protein * i.Portion;
                        carb += fi.Carbs * i.Portion;
                        fat += fi.Fat * i.Portion;
                    }

                _details.Items.Add(new ListViewItem(new[] { Resources.Strings.Calories, cal.ToString("F0"), "-" }));
                _details.Items.Add(new ListViewItem(new[] { Resources.Strings.Protein, pro.ToString("F1") + "g", "-" }));
                _details.Items.Add(new ListViewItem(new[] { Resources.Strings.Carbs, carb.ToString("F1") + "g", "-" }));
                _details.Items.Add(new ListViewItem(new[] { Resources.Strings.Fat, fat.ToString("F1") + "g", "-" }));
            }
            else
            {
                _details.Items.Add(new ListViewItem(new[] { Resources.Strings.NoDietToday, "-", "-" }));
            }

            _details.EndUpdate();

            _status.Text = healthy ? Resources.Strings.StatusHealthy : Resources.Strings.StatusAttention;
            _status.ForeColor = healthy ? Color.Green : Color.OrangeRed;
            _updated.Text = $"Last updated: {System.DateTime.Now:G}";
        }
        catch (System.Exception ex)
        {
            MessageBox.Show(this, $"{Resources.Strings.ErrorGenerateReport}\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }
}
