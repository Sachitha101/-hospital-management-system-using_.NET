using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data; // Data namespace for FoodsContext, FoodItem
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class AddFoodForm : Form
{
    private readonly FoodsContext _foods = new();

    private TextBox _txtName = new() { Width = 320 };
    private NumericUpDown _cal = new() { DecimalPlaces = 0, Maximum = 2000, Width = 120 };
    private NumericUpDown _prot = new() { DecimalPlaces = 1, Increment = 0.1M, Maximum = 500, Width = 120 };
    private NumericUpDown _carb = new() { DecimalPlaces = 1, Increment = 0.1M, Maximum = 500, Width = 120 };
    private NumericUpDown _fat = new() { DecimalPlaces = 1, Increment = 0.1M, Maximum = 500, Width = 120 };

    private Button _btnSave = new() { Text = "Save", Tag = "primary" };
    private Button _btnCancel = new() { Text = "Cancel", DialogResult = DialogResult.Cancel };

    public AddFoodForm()
    {
        Text = "Add Custom Food";
        StartPosition = FormStartPosition.CenterParent; Font = new Font("Nirmala UI", 11f);
        FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; MinimumSize = new Size(560, 340);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(new Label { Text = "Name", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 0);
        layout.Controls.Add(_txtName, 1, 0);

        layout.Controls.Add(new Label { Text = "Calories", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 1);
        layout.Controls.Add(_cal, 1, 1);

        layout.Controls.Add(new Label { Text = "Protein (g)", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 2);
        layout.Controls.Add(_prot, 1, 2);

        layout.Controls.Add(new Label { Text = "Carbs (g)", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 3);
        layout.Controls.Add(_carb, 1, 3);

        layout.Controls.Add(new Label { Text = "Fat (g)", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 4);
        layout.Controls.Add(_fat, 1, 4);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        bottom.Controls.Add(_btnSave); bottom.Controls.Add(_btnCancel);
        layout.Controls.Add(bottom, 0, 5); layout.SetColumnSpan(bottom, 2);

        Controls.Add(layout);

        AcceptButton = _btnSave; CancelButton = _btnCancel;
        _btnSave.Click += (_, __) => Save();
        UiTheme.Apply(this);
    }

    private void Save()
    {
        var name = _txtName.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this, "Enter food name", "Foods", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _foods.FoodItems.Add(new FoodItem
        {
            Name = name,
            Calories = (double)_cal.Value,
            Protein = (double)_prot.Value,
            Carbs = (double)_carb.Value,
            Fat = (double)_fat.Value
        });
        _foods.SaveChanges();
        MessageBox.Show(this, "Food saved", "Foods", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Close();
    }
}
