using System.ComponentModel;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Win_Forms_App.Data;
using Resources = Win_Forms_App.Resources;

namespace Win_Forms_App
{
    public partial class Form1 : Form
    {
        private readonly DietContext _db = new();

        private ComboBox cboLanguage = new();
        private ComboBox cboPatient = new();
        private DateTimePicker dtDate = new();
        private DataGridView grid = new();
        private Button btnAddFood = new();
        private Button btnSave = new();
        private Button btnReport = new();

        private Label lblCalories = new();
        private Label lblProtein = new();
        private Label lblCarbs = new();
        private Label lblFat = new();

        private BindingList<DietEntryItemRow> _rows = new();

        public Form1()
        {
            InitializeComponent();
            InitializeCustomUi();
            LoadData();
        }

        private void InitializeCustomUi()
        {
            Font = new Font("Nirmala UI", 11f, FontStyle.Regular, GraphicsUnit.Point);
            Text = Resources.Strings.AppTitle;
            MinimumSize = new Size(1024, 720);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16),
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Clear();
            Controls.Add(layout);

            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };

            cboLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            cboLanguage.Width = 160;
            cboLanguage.Items.AddRange(new object[] { "English", "?????", "?????" });
            cboLanguage.SelectedIndexChanged += (_, __) => ApplyLanguage();
            cboLanguage.SelectedIndex = 0;

            var lblPatient = new Label { AutoSize = true, Margin = new Padding(16, 12, 8, 8), Name = "lblPatient" };
            var lblDate = new Label { AutoSize = true, Margin = new Padding(16, 12, 8, 8), Name = "lblDate" };

            cboPatient.Width = 260;
            cboPatient.DropDownStyle = ComboBoxStyle.DropDownList;

            dtDate.Width = 180;
            dtDate.Value = DateTime.Today;

            btnAddFood.AutoSize = true;
            btnAddFood.Margin = new Padding(16, 8, 8, 8);
            btnAddFood.Click += BtnAddFood_Click;

            btnSave.AutoSize = true;
            btnSave.Margin = new Padding(8);
            btnSave.Click += BtnSave_Click;

            btnReport.AutoSize = true;
            btnReport.Margin = new Padding(8);
            btnReport.Click += BtnReport_Click;

            top.Controls.Add(new Label { Text = Resources.Strings.Language, AutoSize = true, Margin = new Padding(0, 12, 8, 8) });
            top.Controls.Add(cboLanguage);
            top.Controls.Add(lblPatient);
            top.Controls.Add(cboPatient);
            top.Controls.Add(lblDate);
            top.Controls.Add(dtDate);
            top.Controls.Add(btnAddFood);
            top.Controls.Add(btnSave);
            top.Controls.Add(btnReport);

            layout.Controls.Add(top, 0, 0);

            grid.Dock = DockStyle.Fill;
            grid.AutoGenerateColumns = false;
            grid.AllowUserToAddRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.DataSource = _rows;

            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DietEntryItemRow.Food), HeaderText = Resources.Strings.Food, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DietEntryItemRow.Portion), HeaderText = Resources.Strings.Portion, Width = 120 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DietEntryItemRow.Calories), HeaderText = Resources.Strings.Calories, Width = 120, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DietEntryItemRow.Protein), HeaderText = Resources.Strings.Protein, Width = 120, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DietEntryItemRow.Carbs), HeaderText = Resources.Strings.Carbs, Width = 120, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DietEntryItemRow.Fat), HeaderText = Resources.Strings.Fat, Width = 120, ReadOnly = true });

            layout.Controls.Add(grid, 0, 1);

            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 8,
                RowCount = 1,
                AutoSize = true,
            };
            for (int i = 0; i < bottom.ColumnCount; i++) bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12.5f));

            lblCalories.AutoSize = true; lblProtein.AutoSize = true; lblCarbs.AutoSize = true; lblFat.AutoSize = true;

            bottom.Controls.Add(lblCalories, 0, 0);
            bottom.Controls.Add(lblProtein, 2, 0);
            bottom.Controls.Add(lblCarbs, 4, 0);
            bottom.Controls.Add(lblFat, 6, 0);

            layout.Controls.Add(bottom, 0, 2);

            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            var culture = cboLanguage.SelectedIndex switch
            {
                1 => new CultureInfo("si-LK"),
                2 => new CultureInfo("ta-LK"),
                _ => new CultureInfo("en-US"),
            };
            Thread.CurrentThread.CurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;

            Text = Resources.Strings.AppTitle;
            var patientLabel = Controls.Find("lblPatient", true).FirstOrDefault() as Label;
            var dateLabel = Controls.Find("lblDate", true).FirstOrDefault() as Label;
            if (patientLabel != null) patientLabel.Text = Resources.Strings.Patient;
            if (dateLabel != null) dateLabel.Text = Resources.Strings.Date;

            btnAddFood.Text = Resources.Strings.AddFood;
            btnSave.Text = Resources.Strings.SaveEntry;
            btnReport.Text = Resources.Strings.GenerateReport;

            if (grid.Columns.Count > 0)
            {
                grid.Columns[0].HeaderText = Resources.Strings.Food;
                grid.Columns[1].HeaderText = Resources.Strings.Portion;
                grid.Columns[2].HeaderText = Resources.Strings.Calories;
                grid.Columns[3].HeaderText = Resources.Strings.Protein;
                grid.Columns[4].HeaderText = Resources.Strings.Carbs;
                grid.Columns[5].HeaderText = Resources.Strings.Fat;
            }

            UpdateSummary();
        }

        private void LoadData()
        {
            _db.Database.EnsureCreated();
            var patients = _db.Patients.OrderBy(p => p.Name).ToList();
            if (patients.Count == 0)
            {
                _db.Patients.AddRange(
                    new Patient { Name = "Kamal Perera", Age = 45, Gender = "M", Condition = "Diabetes" },
                    new Patient { Name = "Nimali Silva", Age = 32, Gender = "F", Condition = "Hypertension" }
                );
                _db.SaveChanges();
                patients = _db.Patients.OrderBy(p => p.Name).ToList();
            }

            cboPatient.DisplayMember = nameof(Patient.Name);
            cboPatient.ValueMember = nameof(Patient.Id);
            cboPatient.DataSource = patients;
        }

        private void BtnAddFood_Click(object? sender, EventArgs e)
        {
            using var dlg = new SelectFoodDialog(_db);
            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedItem != null)
            {
                var food = dlg.SelectedItem;
                _rows.Add(new DietEntryItemRow(food.Name, food.Id, 1, food.Calories, food.Protein, food.Carbs, food.Fat));
                UpdateSummary();
            }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (cboPatient.SelectedItem is not Patient patient)
            {
                MessageBox.Show(Resources.Strings.SelectPatientFirst, Resources.Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var entry = new DietEntry
            {
                PatientId = patient.Id,
                Date = DateOnly.FromDateTime(dtDate.Value.Date),
                Items = _rows.Select(r => new DietEntryItem { FoodItemId = r.FoodId, Portion = r.Portion }).ToList()
            };
            _db.DietEntries.Add(entry);
            _db.SaveChanges();
            MessageBox.Show(Resources.Strings.Saved, Resources.Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnReport_Click(object? sender, EventArgs e)
        {
            var totals = GetTotals();
            var msg = string.Format(Resources.Strings.SummaryFormat,
                totals.Calories, totals.Protein, totals.Carbs, totals.Fat);
            MessageBox.Show(msg, Resources.Strings.GenerateReport, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private (double Calories, double Protein, double Carbs, double Fat) GetTotals()
        {
            double cal = 0, pro = 0, carb = 0, fat = 0;
            foreach (var r in _rows)
            {
                cal += r.Calories * r.Portion;
                pro += r.Protein * r.Portion;
                carb += r.Carbs * r.Portion;
                fat += r.Fat * r.Portion;
            }
            return (cal, pro, carb, fat);
        }

        private void UpdateSummary()
        {
            var t = GetTotals();
            lblCalories.Text = $"{Resources.Strings.TotalCalories}: {t.Calories:F0}";
            lblProtein.Text = $"{Resources.Strings.TotalProtein}: {t.Protein:F1}g";
            lblCarbs.Text = $"{Resources.Strings.TotalCarbs}: {t.Carbs:F1}g";
            lblFat.Text = $"{Resources.Strings.TotalFat}: {t.Fat:F1}g";
        }

        private sealed class DietEntryItemRow
        {
            public string Food { get; }
            public int FoodId { get; }
            public double Portion { get; set; }
            public double Calories { get; }
            public double Protein { get; }
            public double Carbs { get; }
            public double Fat { get; }

            public DietEntryItemRow(string food, int foodId, double portion, double calories, double protein, double carbs, double fat)
            {
                Food = food; FoodId = foodId; Portion = portion; Calories = calories; Protein = protein; Carbs = carbs; Fat = fat;
            }
        }
    }
}
