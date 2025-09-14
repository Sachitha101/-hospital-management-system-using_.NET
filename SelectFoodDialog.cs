using Win_Forms_App.Data;
using Resources = Win_Forms_App.Resources;

namespace Win_Forms_App;

public class SelectFoodDialog : Form
{
    private readonly DietContext _db;
    private ListBox _list = new();
    private NumericUpDown _portion = new() { DecimalPlaces = 1, Increment = 0.5M, Minimum = 0.5M, Maximum = 10M, Value = 1M, Width = 100 };
    private Button _ok = new() { Text = "OK", DialogResult = DialogResult.OK };
    private Button _cancel = new() { Text = "Cancel", DialogResult = DialogResult.Cancel };

    public FoodItem? SelectedItem { get; private set; }

    public SelectFoodDialog(DietContext db)
    {
        _db = db;
        Text = Resources.Strings.AddFood;
        Font = new Font("Nirmala UI", 10.5f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = MaximizeBox = false;
        AcceptButton = _ok; CancelButton = _cancel;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _list.Dock = DockStyle.Fill;
        _list.DisplayMember = nameof(FoodItem.Name);
        _list.DataSource = _db.FoodItems.OrderBy(f => f.Name).ToList();

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        bottom.Controls.Add(_cancel);
        bottom.Controls.Add(_ok);
        bottom.Controls.Add(new Label { Text = Resources.Strings.Portion, AutoSize = true, Margin = new Padding(8, 10, 8, 0) });
        bottom.Controls.Add(_portion);

        layout.Controls.Add(_list, 0, 0); layout.SetColumnSpan(_list, 2);
        layout.Controls.Add(bottom, 0, 1); layout.SetColumnSpan(bottom, 2);
        Controls.Add(layout);

        _ok.Click += (_, __) =>
        {
            if (_list.SelectedItem is FoodItem f)
            {
                SelectedItem = new FoodItem
                {
                    Id = f.Id,
                    Name = f.Name,
                    Calories = f.Calories * (double)_portion.Value,
                    Protein = f.Protein * (double)_portion.Value,
                    Carbs = f.Carbs * (double)_portion.Value,
                    Fat = f.Fat * (double)_portion.Value
                };
            }
            else
            {
                DialogResult = DialogResult.None;
            }
        };
    }
}
