// Topic Tags: UI/UX+Accessibility; Docs+Onboarding
// Role: Centralized theming + dynamic font/language application; ensures consistent colors, contrast, control styling.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;
using Win_Forms_App.Resources;

namespace Win_Forms_App.UI;

// Central theming + language font selection helper (applied dynamically to open forms)
public static class UiTheme
{
    // Current theme name (persisted via SettingsStore)
    public static string CurrentTheme { get; private set; } = SettingsStore.Theme ?? "Dark";
    public static bool IsDark => CurrentTheme.Equals("Dark", System.StringComparison.OrdinalIgnoreCase);

    // Current UI language (display label)
    public static string CurrentLanguage { get; private set; } = SettingsStore.Language;

    // Internal palette model (two concrete instances below)
    private sealed class Palette
    {
        public required Color Background { get; init; }
        public required Color Surface { get; init; }
        public required Color Foreground { get; init; }
        public required Color Muted { get; init; }
        public required Color Accent { get; init; }
        public required Color Button { get; init; }
        public required Color ButtonHover { get; init; }
        public required Color ButtonDown { get; init; }
        public required Color Border { get; init; }
        public required Color Input { get; init; }
        public required Color DisabledText { get; init; }
    }

    // Dark palette (default)
    private static readonly Palette DarkPalette = new()
    {
        Background = Color.FromArgb(18, 22, 28),
        Surface = Color.FromArgb(28, 33, 40),
        Foreground = Color.FromArgb(248, 250, 252),
        Muted = Color.FromArgb(185, 190, 200),
        Accent = Color.FromArgb(88, 101, 242),
        Button = Color.FromArgb(46, 51, 59),
        ButtonHover = Color.FromArgb(56, 61, 70),
        ButtonDown = Color.FromArgb(68, 76, 88),
        Border = Color.FromArgb(60, 65, 75),
        Input = Color.FromArgb(23, 27, 34),
        DisabledText = Color.FromArgb(200, 200, 205),
    };

    // Light palette (raised contrast so text does not wash out)
    private static readonly Palette LightPalette = new()
    {
        Background = Color.FromArgb(244, 247, 250),      // subtle gray for depth
        Surface    = Color.FromArgb(255, 255, 255),
        Foreground = Color.FromArgb(20, 24, 28),          // darker text for better legibility
        Muted      = Color.FromArgb(64, 72, 80),          // stronger than before
        Accent     = Color.FromArgb(0, 120, 212),
        Button     = Color.FromArgb(238, 242, 247),
        ButtonHover= Color.FromArgb(230, 236, 242),
        ButtonDown = Color.FromArgb(221, 228, 236),
        Border     = Color.FromArgb(176, 184, 196),       // darker border for definition
        Input      = Color.FromArgb(255, 255, 255),       // pure white for inputs
        DisabledText = Color.FromArgb(128, 134, 140),
    };

    private static Palette _p = SettingsStore.Theme == "Light" ? LightPalette : DarkPalette; // active palette reference

    // Expose color values as static properties for reuse
    public static class Colors
    {
        public static Color Background => _p.Background;
        public static Color Surface => _p.Surface;
        public static Color Foreground => _p.Foreground;
        public static Color Muted => _p.Muted;
        public static Color Accent => _p.Accent;
        public static Color Button => _p.Button;
        public static Color ButtonHover => _p.ButtonHover;
        public static Color ButtonDown => _p.ButtonDown;
        public static Color Border => _p.Border;
        public static Color Input => _p.Input;
        public static Color DisabledText => _p.DisabledText;
    }

    // Switch theme + persist + refresh open forms
    public static void SetTheme(string theme)
    {
        var t = (theme?.Equals("Light", System.StringComparison.OrdinalIgnoreCase) ?? false) ? "Light" : "Dark";
        CurrentTheme = t;
        _p = t == "Light" ? LightPalette : DarkPalette;
        SettingsStore.Theme = t;
        ApplyToOpenForms();
    }

    // Change language + choose appropriate font family fallback
    public static void SetLanguage(string displayName)
    {
        SettingsStore.Language = displayName;
        CurrentLanguage = displayName;

        try
        {
            CultureInfo culture;
            if (displayName == "?????") culture = new CultureInfo("si-LK");
            else if (displayName == "?????") culture = new CultureInfo("ta-LK");
            else culture = new CultureInfo("en");
            Strings.Culture = culture; // switch resource culture
        }
        catch { Strings.Culture = CultureInfo.CurrentUICulture; }

        // Pick language-specific font (fallback chain)
        string family;
        if (displayName == "?????") family = PickAvailableFont(new[] { "Iskoola Pota", "Nirmala UI", "Segoe UI" });
        else if (displayName == "?????") family = PickAvailableFont(new[] { "Latha", "Nirmala UI", "Segoe UI" });
        else family = PickAvailableFont(new[] { "Segoe UI Variable Display", "Segoe UI", "Nirmala UI" });

        ApplyFontToOpenForms(family);
    }

    // Return first installed font from candidate list
    private static string PickAvailableFont(string[] candidates)
    {
        using var ifc = new InstalledFontCollection();
        foreach (var name in candidates)
        {
            foreach (var f in ifc.Families)
            {
                if (string.Equals(f.Name, name, System.StringComparison.OrdinalIgnoreCase))
                    return name;
            }
        }
        return SystemFonts.DefaultFont.FontFamily.Name; // ultimate fallback
    }

    // Apply base font to all currently open forms (and descendants)
    private static void ApplyFontToOpenForms(string familyName)
    {
        foreach (Form f in Application.OpenForms)
        {
            try
            {
                var newFont = new Font(familyName, f.Font.Size, f.Font.Style);
                f.Font = newFont;
                ApplyFontRecursive(f, newFont);
            }
            catch { }
        }
    }

    // Recursively replace fonts (preserve style per control)
    private static void ApplyFontRecursive(Control c, Font font)
    {
        foreach (Control child in c.Controls)
        {
            try { child.Font = new Font(font, child.Font.Style); } catch { }
            if (child.HasChildren) ApplyFontRecursive(child, font);
        }
    }

    // Re-apply theme colors to every open top-level form
    public static void ApplyToOpenForms()
    {
        foreach (Form f in Application.OpenForms)
        {
            try { Apply(f); } catch { }
        }
    }

    // Apply theme to a specific form (recursively styles all children)
    public static void Apply(Form form)
    {
        form.BackColor = Colors.Background;
        form.ForeColor = Colors.Foreground;

        StyleControl(form);
        form.ControlAdded += (_, e) => { if (e.Control != null) StyleControl(e.Control); };
    }

    // Core styling logic per control type
    private static void StyleControl(Control c)
    {
        if (c is null) return;

        c.ControlAdded -= OnControlAddedForTheme; // avoid multiple subscriptions
        c.ControlAdded += OnControlAddedForTheme;

        // Simple explicit type chain (avoid pattern matching preview issues)
        if (c is GroupBox gb)
        {
            gb.BackColor = Colors.Background;
            gb.ForeColor = Colors.Foreground;
        }
        else if (c is LinkLabel lnk)
        {
            try { lnk.UseCompatibleTextRendering = true; } catch { }
            lnk.LinkColor = Colors.Accent;
            lnk.ActiveLinkColor = Colors.Accent;
            lnk.VisitedLinkColor = Colors.Accent;
            lnk.ForeColor = Colors.Foreground;
        }
        else if (c is Label lbl)
        {
            try { lbl.UseCompatibleTextRendering = true; } catch { }
            lbl.ForeColor = Colors.Foreground;
        }
        else if (c is TableLayoutPanel)
        {
            StylePanelLike(c);
        }
        else if (c is FlowLayoutPanel)
        {
            StylePanelLike(c);
        }
        else if (c is Panel)
        {
            StylePanelLike(c);
        }
        else if (c is Button btn)
        {
            try { btn.UseCompatibleTextRendering = true; } catch { }
            btn.UseVisualStyleBackColor = false;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Colors.Border;
            btn.FlatAppearance.MouseOverBackColor = Colors.ButtonHover;
            btn.FlatAppearance.MouseDownBackColor = Colors.ButtonDown;

            // Variant styling (primary / danger / default)
            var isPrimary = Equals(btn.Tag, "primary");
            // Treat textual Delete buttons as danger automatically
            bool looksDelete = !string.IsNullOrWhiteSpace(btn.Text) && btn.Text.Trim().ToLowerInvariant().Contains("delete");
            var isDanger = Equals(btn.Tag, "danger") || looksDelete;
            if (isPrimary)
            {
                btn.BackColor = Colors.Accent;
                btn.ForeColor = IsDark ? Color.White : Color.White;
            }
            else if (isDanger)
            {
                var danger = Color.FromArgb(200, 60, 60);
                btn.BackColor = danger;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, 80, 80);
                btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(160, 40, 40);
            }
            else
            {
                btn.BackColor = Colors.Button;
                btn.ForeColor = Colors.Foreground;
            }

            if (!btn.Font.Bold)
                btn.Font = new Font(btn.Font, FontStyle.Bold);
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.Cursor = Cursors.Hand;
            if (btn.Padding.Horizontal < 18 || btn.Padding.Vertical < 10)
                btn.Padding = new Padding(18, 10, 18, 10);

            // Auto width heuristic for longer labels
            int baseWidth = 140;
            if (btn.Text.Length > 12) baseWidth = 180;
            if (btn.Text.Length > 18) baseWidth = 210;
            if (btn.MinimumSize.Width < baseWidth) btn.MinimumSize = new Size(baseWidth, 46);

            btn.AutoSize = false;
            btn.MouseEnter += (_, __) =>
            {
                if (isPrimary) btn.BackColor = ControlPaint.Light(Colors.Accent);
                else if (isDanger) btn.BackColor = Color.FromArgb(220, 80, 80);
                else btn.BackColor = Colors.ButtonHover;
            };
            btn.MouseLeave += (_, __) =>
            {
                if (isPrimary) btn.BackColor = Colors.Accent;
                else if (isDanger) btn.BackColor = Color.FromArgb(200, 60, 60);
                else btn.BackColor = Colors.Button;
            };
            btn.EnabledChanged += (_, __) => btn.ForeColor = btn.Enabled ? (isPrimary || isDanger ? Color.White : Colors.Foreground) : Colors.DisabledText;
            Round(btn, 8); // rounded rectangle
        }
        else if (c is TextBox tb)
        {
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.BackColor = Colors.Input;
            tb.ForeColor = Colors.Foreground;
        }
        else if (c is ComboBox cb)
        {
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = Colors.Input;
            cb.ForeColor = Colors.Foreground;
        }
        else if (c is DateTimePicker dtp)
        {
            dtp.CalendarMonthBackground = Colors.Input;
            dtp.CalendarTitleBackColor = Colors.Input;
            dtp.CalendarForeColor = Colors.Foreground;
            dtp.CalendarTitleForeColor = Colors.Foreground;
            dtp.BackColor = Colors.Input;
            dtp.ForeColor = Colors.Foreground;
        }
        else if (c is ListBox lb)
        {
            lb.BackColor = Colors.Input;
            lb.ForeColor = Colors.Foreground;
        }
        else if (c is ListView lv)
        {
            lv.BackColor = Colors.Surface;
            lv.ForeColor = Colors.Foreground;
            lv.BorderStyle = BorderStyle.FixedSingle;
        }
        else if (c is DataGridView dgv)
        {
            dgv.BorderStyle = BorderStyle.None;
            dgv.BackgroundColor = Colors.Surface;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Colors.Surface;
            // Higher-contrast headers on light theme
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = IsDark ? Colors.Muted : Colors.Foreground;
            dgv.DefaultCellStyle.BackColor = Colors.Surface;
            dgv.DefaultCellStyle.ForeColor = Colors.Foreground;
            dgv.DefaultCellStyle.SelectionBackColor = IsDark ? ControlPaint.Light(Colors.ButtonHover) : Color.FromArgb(220, 235, 252);
            dgv.DefaultCellStyle.SelectionForeColor = Colors.Foreground;
            dgv.GridColor = Colors.Border;
        }

        // Recurse into children
        foreach (Control child in c.Controls)
            StyleControl(child);

        c.Resize += (_, __) => { if (c is Button b) Round(b, 8); };

        // Ensure surfaces adopt surface background
        if (c is Button || c is Label || c is LinkLabel)
        {
            c.ParentChanged += (_, __) =>
            {
                if (c.Parent != null && (c.Parent.Tag as string) == "surface")
                    c.Parent.BackColor = Colors.Surface;
            };
        }
    }

    // Panels / container styling helper
    private static void StylePanelLike(Control c)
    {
        var tag = c.Tag as string;
        c.BackColor = (tag == "surface" || tag == "card") ? Colors.Surface : Colors.Background;
        c.ForeColor = Colors.Foreground;
    }

    // On any child added, style it immediately
    private static void OnControlAddedForTheme(object? sender, ControlEventArgs e)
    {
        if (e.Control != null) StyleControl(e.Control);
    }

    // Apply rounded clipping region to control
    private static void Round(Control c, int radius)
    {
        if (c.Width <= 0 || c.Height <= 0) return;
        using var path = new GraphicsPath();
        var r = new Rectangle(0, 0, c.Width, c.Height);
        int d = radius * 2;
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        c.Region = new Region(path);
    }
}
