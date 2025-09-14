using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

// Nurse form to capture raw diet intake for a patient for a day (later reviewed by doctor)
public class NurseDietEntryForm : Form
{
    private readonly DietContext _db;      // shared EF context
    private readonly Patient _patient;     // target patient

    // Input controls
    private DateTimePicker _date = new() { Value = DateTime.Today, Format = DateTimePickerFormat.Custom, CustomFormat = "dddd, MMMM dd, yyyy" };
    private ComboBox _food = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 }; // food item
    private NumericUpDown _portion = new() { DecimalPlaces = 1, Increment = 0.5M, Minimum = 0.5M, Maximum = 10, Value = 1, Width = 120 }; // portion size
    private ListView _items = new() { View = View.Details, FullRowSelect = true, Width = 640, Height = 260 }; // collected intake rows

    // Commands
    private Button _btnAdd = new() { Text = "Add" };
    private Button _btnRemove = new() { Text = "Remove" };
    private Button _btnSave = new() { Text = "Save" };
    private Button _btnCancel = new() { Text = "Cancel", DialogResult = DialogResult.Cancel };

    public NurseDietEntryForm(DietContext db, Patient patient)
    {
        _db = db; _patient = patient;
        Text = $"Diet Entry - {patient.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(820, 560);

        // Table configuration
        _items.Columns.Add("Food", 420);
        _items.Columns.Add("Portion", 160);

        // Layout grid
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Date picker row
        layout.Controls.Add(new Label { Text = "Date", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 0);
        layout.Controls.Add(_date, 1, 0);

        // Food + portion input row
        var row = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        row.Controls.Add(new Label { Text = "Food", AutoSize = true, Margin = new Padding(0, 8, 8, 8) });
        row.Controls.Add(_food);
        row.Controls.Add(new Label { Text = "Portion", AutoSize = true, Margin = new Padding(16, 8, 8, 8) });
        row.Controls.Add(_portion);
        row.Controls.Add(_btnAdd);
        row.Controls.Add(_btnRemove);
        layout.Controls.Add(row, 0, 1); layout.SetColumnSpan(row, 2);

        // Intake list
        _items.Dock = DockStyle.Fill;
        layout.Controls.Add(_items, 0, 2); layout.SetColumnSpan(_items, 2);

        // Bottom action bar
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        bottom.Controls.Add(_btnSave);
        bottom.Controls.Add(_btnCancel);
        layout.Controls.Add(bottom, 0, 3); layout.SetColumnSpan(bottom, 2);

        Controls.Add(layout);

        // Events
        Load += (_, __) => Init();
        _btnAdd.Click += (_, __) => AddItem();
        _btnRemove.Click += (_, __) => RemoveItem();
        _btnSave.Click += (_, __) => SaveEntry();

        // UX shortcuts / enabling logic
        AcceptButton = _btnSave; CancelButton = _btnCancel;
        _btnSave.Enabled = false; _btnRemove.Enabled = false;
        _items.ItemSelectionChanged += (_, __) => _btnRemove.Enabled = _items.SelectedItems.Count > 0;
        _items.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) RemoveItem(); };
        _btnAdd.Click += (_, __) => _btnSave.Enabled = _items.Items.Count > 0;
        _btnRemove.Click += (_, __) => _btnSave.Enabled = _items.Items.Count > 0;

        UiTheme.Apply(this);
    }

    // Populate food list
    private void Init()
    {
        _food.DataSource = _db.FoodItems.OrderBy(f => f.Name).ToList();
        _food.DisplayMember = nameof(FoodItem.Name);
        _food.ValueMember = nameof(FoodItem.Id);
    }

    // Add intake row (store tuple in Tag for later persistence)
    private void AddItem()
    {
        if (_food.SelectedItem is not FoodItem f) return;
        var li = new ListViewItem(new[] { f.Name, _portion.Value.ToString("F1") })
        {
            Tag = (f.Id, Portion: (double)_portion.Value)
        };
        _items.Items.Add(li);
        _btnSave.Enabled = _items.Items.Count > 0;
    }

    // Remove selected intake row
    private void RemoveItem()
    {
        if (_items.SelectedItems.Count > 0)
        {
            _items.Items.Remove(_items.SelectedItems[0]);
            _btnSave.Enabled = _items.Items.Count > 0;
        }
    }

    // Persist DietEntry + its items
    private void SaveEntry()
    {
        var entry = new DietEntry
        {
            PatientId = _patient.Id,
            Date = DateOnly.FromDateTime(_date.Value.Date)
        };
        foreach (ListViewItem it in _items.Items)
        {
            var (foodId, portion) = ((int foodId, double portion))it.Tag!;
            entry.Items.Add(new DietEntryItem { FoodItemId = foodId, Portion = portion });
        }
        _db.DietEntries.Add(entry);
        _db.SaveChanges();
        MessageBox.Show(this, "Diet entry saved", "Diet Entry", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Close();
    }
}
