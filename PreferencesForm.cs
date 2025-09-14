// Topic Tags: UI/UX+Accessibility; Docs+Onboarding
// Role: User preference surface (theme, accessibility flags) enabling personalized experience.
// WALKTHROUGH: Demonstrates Form inheritance, control composition, event wiring, local function (Render), stateful UI refresh, simple persistence via SettingsStore.

using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class PreferencesForm : Form // Inherits Form (base UI class)
{
    // Private readonly fields (encapsulation) – each control reused across category renders
    private readonly ListBox _categories = new() { Width = 180, Dock = DockStyle.Fill, IntegralHeight = false };

    // Theme toggle cluster (composition of FlowLayoutPanel + Button + Label)
    private readonly FlowLayoutPanel _themeToggleRow = new() { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
    private readonly Button _themeToggle = new() { Width = 40, Height = 32, Text = string.Empty, Tag = "icon" }; // Tag used by theme engine for variant styling
    private readonly CheckBox _highContrast = new() { Text = "High contrast mode" };
    private readonly CheckedListBox _goals = new() { Width = 260, Height = 120 }; // demo multi-select list
    private readonly ComboBox _routine = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly Button _btnSkip = new() { Text = "Skip" };
    private readonly Button _btnSave = new() { Text = "Save", Tag = "primary" };

    public PreferencesForm()
    {
        Text = "Preferences"; // property initializer
        StartPosition = FormStartPosition.CenterParent; // dialog style
        Font = new Font("Nirmala UI", 11f);
        FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; // restrict resize
        MinimumSize = new Size(720, 560);

        // Root grid layout (TableLayoutPanel demonstrates dock fill + proportional sizing)
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        // Left category list (acts as navigation – simple ViewModel pattern via index)
        _categories.Items.AddRange(new object[] { "Theme", "Notifications", "Accessibility" });
        _categories.SelectedIndex = 0;
        var catHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), Tag = "surface", Width = 200 }; // Tag => themed surface
        catHost.Controls.Add(_categories);
        root.Controls.Add(catHost, 0, 0);

        // Right details area – rebuilt on selection change (Render local function)
        var details = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Padding = new Padding(16), Tag = "surface" };
        details.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.Controls.Add(details, 1, 0);

        // Initialize control state from persisted settings (SettingsStore static properties)
        _highContrast.Checked = SettingsStore.HighContrast;
        _goals.Items.AddRange(new object[] { "Digestion", "Immunity", "Stress Relief", "Sleep" });
        _routine.Items.AddRange(new object[] { "Morning", "Evening", "Seasonal (Monsoon)" });
        _routine.SelectedIndex = 0;

        // Icons / label for theme toggle (ternary based on UiTheme.IsDark)
        _themeToggle.Image = UiTheme.IsDark ? FluentThemeIcon(false) : FluentThemeIcon(true);
        var themeName = new Label { Text = UiTheme.CurrentTheme, AutoSize = true };
        _themeToggleRow.Controls.Add(_themeToggle);
        _themeToggleRow.Controls.Add(new Label { Text = "Theme", AutoSize = true, Margin = new Padding(8, 6, 8, 0) });
        _themeToggleRow.Controls.Add(themeName);

        // Bottom action bar (RightToLeft flow for primary on right)
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        bar.Controls.Add(_btnSave); bar.Controls.Add(_btnSkip);
        root.Controls.Add(bar, 0, 1); root.SetColumnSpan(bar, 2);

        // LOCAL FUNCTION: Encapsulates category-driven detail panel composition (clear + add controls). Demonstrates switch expression over SelectedIndex.
        void Render()
        {
            details.SuspendLayout();
            details.Controls.Clear();
            switch (_categories.SelectedIndex)
            {
                case 0: // Theme
                    details.Controls.Add(new Label { Text = "Theme", AutoSize = true }, 0, 0);
                    details.Controls.Add(_themeToggleRow, 1, 0);
                    break;
                case 1: // Notifications (placeholder demo switches)
                    details.Controls.Add(new Label { Text = "Push notifications", AutoSize = true }, 0, 0);
                    details.Controls.Add(new CheckBox { Text = "Enabled" }, 1, 0);
                    details.Controls.Add(new Label { Text = "Email reports", AutoSize = true }, 0, 1);
                    details.Controls.Add(new CheckBox { Text = "Enabled" }, 1, 1);
                    break;
                case 2: // Accessibility features
                    details.Controls.Add(new Label { Text = "High contrast", AutoSize = true }, 0, 0);
                    details.Controls.Add(_highContrast, 1, 0);
                    details.Controls.Add(new Label { Text = "Wellness goals", AutoSize = true }, 0, 1);
                    details.Controls.Add(_goals, 1, 1);
                    details.Controls.Add(new Label { Text = "Routine", AutoSize = true }, 0, 2);
                    details.Controls.Add(_routine, 1, 2);
                    break;
            }
            details.ResumeLayout();
        }

        // Initial render
        Render();

        // Event wiring (+= lambda expressions) – reactive UI pattern
        _categories.SelectedIndexChanged += (_, __) => Render();
        _btnSkip.Click += (_, __) => Close();
        _btnSave.Click += (_, __) => Save();
        _themeToggle.Click += (_, __) =>
        {
            var next = UiTheme.IsDark ? "Light" : "Dark"; // toggling string state
            UiTheme.SetTheme(next);                      // apply global theme
            themeName.Text = UiTheme.CurrentTheme;       // reflect change
            _themeToggle.Image = FluentThemeIcon(!UiTheme.IsDark);
        };

        UiTheme.Apply(this); // style pass (color + fonts)
    }

    // Icon drawing helper – demonstrates GDI+ basic geometry & conditional branch
    private Image FluentThemeIcon(bool light)
    {
        var color = UiTheme.Colors.Foreground;
        int size = 22; var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (light)
        {
            using var pen = new Pen(color, 2f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
            float cx = size / 2f, cy = size / 2f, rad = size * 0.22f;
            g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
            float rr = rad + 4;
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f * (MathF.PI / 180f);
                var p1 = new PointF(cx + rad * MathF.Cos(ang), cy + rad * MathF.Sin(ang));
                var p2 = new PointF(cx + (rr + 2) * MathF.Cos(ang), cy + (rr + 2) * MathF.Sin(ang));
                g.DrawLine(pen, p1, p2);
            }
        }
        else
        {
            using var pen = new Pen(color, 2f);
            var outer = new RectangleF(size * 0.18f, size * 0.12f, size * 0.62f, size * 0.62f);
            var inner = new RectangleF(size * 0.32f, size * 0.12f, size * 0.62f, size * 0.62f);
            using var gp = new System.Drawing.Drawing2D.GraphicsPath();
            gp.AddArc(outer, 50, 260);
            gp.AddArc(inner, 230, -260);
            gp.CloseFigure();
            g.DrawPath(pen, gp);
        }
        return bmp;
    }

    // Persistence: simple two-setting save (would extend for others later)
    private void Save()
    {
        SettingsStore.Theme = UiTheme.CurrentTheme;
        SettingsStore.HighContrast = _highContrast.Checked;
        MessageBox.Show(this, "Preferences saved", "Preferences", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Close();
    }
}
