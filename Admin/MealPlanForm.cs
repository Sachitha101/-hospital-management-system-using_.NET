// Form for building + submitting a daily patient MealPlan (admin / nurse side)
// WALKTHROUGH: Demonstrates list editing pattern (ListView as temporary staging), tuple Tag storage, workflow states (Draft vs Submitted).
// Concepts: EF Core context injection via constructor, UI composition with TableLayoutPanel + FlowLayoutPanel, optimistic enabling of action buttons.

using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class MealPlanForm : Form
{
    // Db contexts injected (separate contexts for plans + food master data)
    private readonly DietPlansContext _plans;
    private readonly FoodsContext _foods;
    private readonly Patient _patient; // target patient

    // Field controls (persist for event handlers)
    private DateTimePicker _date = new() { Value = DateTime.Today, Format = DateTimePickerFormat.Custom, CustomFormat = "dddd,  MMMM dd,  yyyy", Dock = DockStyle.Left, Width = 320 };
    private TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true, Dock = DockStyle.Fill };
    private ComboBox _food = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private ComboBox _mealTime = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 }; // Breakfast/Lunch/Dinner/Snack
    private NumericUpDown _portion = new() { DecimalPlaces = 1, Increment = 0.5M, Minimum = 0.5M, Maximum = 10, Value = 1, Width = 100 }; // serving size
    private ListView _items = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill }; // planned items table

    // Actions (Tag used by UiTheme for variant styles)
    private Button _btnAdd = new() { Text = "Add Item", Tag = "primary" };
    private Button _btnRemove = new() { Text = "Remove", Tag = "danger" };
    private Button _btnSaveDraft = new() { Text = "Save Draft" , Tag = "surface"};
    private Button _btnSubmit = new() { Text = "Submit for Approval", Tag = "primary" };
    private Button _btnCancel = new() { Text = "Cancel" };
    private Button _btnAddFood = new() { Text = "Add Custom Food" }; // quick food add dialog

    public MealPlanForm(DietPlansContext plans, FoodsContext foods, Patient patient)
    {
        _plans = plans; _foods = foods; _patient = patient;
        Text = $"Meal Plan - {patient.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimumSize = new Size(960, 660);

        // Configure columns for item list (MealTime / Food / Portion)
        _items.Columns.Add("Meal Time", 140);
        _items.Columns.Add("Food", 420);
        _items.Columns.Add("Portion", 100);

        // Root grid layout (semantic rows)
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(16) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 75));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Date
        root.Controls.Add(new Label { Text = "Date", AutoSize = true, Margin = new Padding(0, 8, 12, 8) }, 0, 0);
        root.Controls.Add(_date, 1, 0);

        // Notes (panel wrapper allows TextBox dock Fill)
        root.Controls.Add(new Label { Text = "Notes", AutoSize = true, Margin = new Padding(0, 8, 12, 8) }, 0, 1);
        var notesPanel = new Panel { Dock = DockStyle.Fill }; notesPanel.Controls.Add(_notes); root.Controls.Add(notesPanel, 1, 1);

        // Inputs row (FlowLayoutPanel for responsive wrap)
        var inputs = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 8, 0, 8) };
        inputs.Controls.Add(new Label { Text = "Meal Time", AutoSize = true, Margin = new Padding(0, 10, 8, 8) }); inputs.Controls.Add(_mealTime);
        inputs.Controls.Add(new Label { Text = "Food", AutoSize = true, Margin = new Padding(16, 10, 8, 8) }); inputs.Controls.Add(_food);
        inputs.Controls.Add(new Label { Text = "Portion", AutoSize = true, Margin = new Padding(16, 10, 8, 8) }); inputs.Controls.Add(_portion);
        _btnAdd.Margin = new Padding(16, 6, 8, 6); inputs.Controls.Add(_btnAdd);
        _btnRemove.Margin = new Padding(0, 6, 8, 6); inputs.Controls.Add(_btnRemove);
        _btnAddFood.Margin = new Padding(0, 6, 0, 6); inputs.Controls.Add(_btnAddFood);
        root.Controls.Add(new Panel(), 0, 2); root.Controls.Add(inputs, 1, 2);

        // Items list
        root.Controls.Add(new Label { Text = "Items", AutoSize = true, Margin = new Padding(0, 4, 12, 8) }, 0, 3); root.Controls.Add(_items, 1, 3);

        // Action bar (right-aligned via RightToLeft flow)
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Margin = new Padding(0, 12, 0, 0) };
        _btnSaveDraft.Width = 140; _btnCancel.Width = 140; _btnRemove.Width = 140; _btnAdd.Width = 150; _btnAddFood.Width = 190; _btnSubmit.Width = 210;
        actions.Controls.Add(_btnSubmit); actions.Controls.Add(_btnSaveDraft); actions.Controls.Add(_btnCancel);
        root.Controls.Add(new Panel(), 0, 4); root.Controls.Add(actions, 1, 4);

        Controls.Add(root);

        // Events (lambdas capture this)
        Load += (_, __) => Init();
        _btnAdd.Click += (_, __) => AddItem();
        _btnRemove.Click += (_, __) => RemoveItem();
        _btnSaveDraft.Click += (_, __) => SaveDraft();
        _btnSubmit.Click += (_, __) => SubmitPlan();
        _btnCancel.Click += (_, __) => Close();
        _btnAddFood.Click += (_, __) => { using var f = new AddFoodForm(); f.ShowDialog(this); RefreshFoods(); };

        // Keyboard / selection helpers
        AcceptButton = _btnSubmit; CancelButton = _btnCancel;
        _btnSaveDraft.Enabled = false; _btnSubmit.Enabled = false; _btnRemove.Enabled = false; // enable only after first item added
        _items.ItemSelectionChanged += (_, __) => _btnRemove.Enabled = _items.SelectedItems.Count > 0;
        _items.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) RemoveItem(); };

        UiTheme.Apply(this);
    }

    private void Init()
    {
        _foods.Database.EnsureCreated();
        _food.DataSource = _foods.FoodItems.OrderBy(f => f.Name).ToList();
        _food.DisplayMember = nameof(FoodItem.Name); _food.ValueMember = nameof(FoodItem.Id);
        _mealTime.Items.AddRange(new object[] { "Breakfast", "Lunch", "Dinner", "Snack" }); _mealTime.SelectedIndex = 0;
    }

    private void RefreshFoods()
    {
        int? selId = null;
        if (_food.SelectedValue != null)
        {
            if (_food.SelectedValue is int v) selId = v;
            else if (int.TryParse(_food.SelectedValue.ToString(), out var parsed)) selId = parsed;
            else if (_food.SelectedItem is FoodItem fi) selId = fi.Id;
        }
        var list = _foods.FoodItems.OrderBy(f => f.Name).ToList();
        _food.DisplayMember = nameof(FoodItem.Name); _food.ValueMember = nameof(FoodItem.Id); _food.DataSource = list;
        if (selId.HasValue && list.Any(f => f.Id == selId.Value)) _food.SelectedValue = selId.Value; else if (list.Count > 0) _food.SelectedIndex = 0; else _food.SelectedIndex = -1;
    }

    private void AddItem()
    {
        if (_food.SelectedItem is not FoodItem f) return;
        var li = new ListViewItem(new[] { _mealTime.Text, f.Name, _portion.Value.ToString("F1") })
        { Tag = (f.Id, Portion: (double)_portion.Value, MealTime: _mealTime.Text) }; // store tuple for persistence
        _items.Items.Add(li);
        bool has = _items.Items.Count > 0; _btnSaveDraft.Enabled = has; _btnSubmit.Enabled = has;
    }

    private void RemoveItem()
    {
        if (_items.SelectedItems.Count == 0) return;
        _items.Items.Remove(_items.SelectedItems[0]);
        bool has = _items.Items.Count > 0; _btnSaveDraft.Enabled = has; _btnSubmit.Enabled = has; _btnRemove.Enabled = has;
    }

    private MealPlan BuildBasePlan()
    {
        var plan = new MealPlan { PatientId = _patient.Id, Date = DateOnly.FromDateTime(_date.Value.Date), Notes = _notes.Text };
        foreach (ListViewItem it in _items.Items)
        {
            var (foodId, portion, mealTime) = ((int foodId, double portion, string mealTime))it.Tag!;
            plan.Items.Add(new MealPlanItem { FoodItemId = foodId, Portion = portion, MealTime = mealTime });
        }
        return plan;
    }

    private void SaveDraft()
    {
        var plan = BuildBasePlan(); plan.Status = MealPlanStatus.Draft; _plans.MealPlans.Add(plan); _plans.SaveChanges();
        MessageBox.Show(this, "Draft saved", "Meal Plan", MessageBoxButtons.OK, MessageBoxIcon.Information); Close();
    }

    private void SubmitPlan()
    {
        var plan = BuildBasePlan(); plan.Status = MealPlanStatus.Submitted; plan.SubmittedByRole = SubmitterRole.Nurse; plan.SubmittedByUserId = 1; plan.ConfirmationMode = ConfirmationMode.Doctor;
        _plans.MealPlans.Add(plan); _plans.SaveChanges();
        MessageBox.Show(this, "Plan submitted for doctor approval", "Meal Plan", MessageBoxButtons.OK, MessageBoxIcon.Information); Close();
    }
}
