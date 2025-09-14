// WALKTHROUGH: WelcomeForm serves as the entry navigation hub (role selection).
// Highlights: Form inheritance, control composition (TableLayoutPanels / FlowPanels), custom drawing (Graphics, GDI+),
// event-driven navigation (button.Click -> login -> dashboard), theming toggler, pattern matching in switch expression.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class WelcomeForm : Form
{
    // Action buttons (fields so they can be updated when theme toggles)
    private readonly Button _btnAdmin = new() { Text = "Admin", Tag = "primary" };
    private readonly Button _btnDoctor = new() { Text = "Doctor", Tag = "primary" };
    private readonly Button _btnNurse = new() { Text = "Nurse", Tag = "primary" };
    private readonly Button _btnPrefs = new() { Text = "Preferences" };
    private readonly AnimatedIconButton _btnTheme = new() { Width = 42, Height = 36 }; // custom control with animation + icon factory

    private readonly LinkLabel _lnkAbout = new() { Text = "About AyurCare", AutoSize = true };

    public WelcomeForm()
    {
        Text = "Welcome"; // Window caption
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI Variable Display", 11f);
        FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; // dialog style (prevents resizing)
        MinimumSize = new Size(900, 620);

        try { Icon = AppBranding.GetAppIcon(); } catch { /* ignore icon load failures */ }

        // On load adjust window to working area (multi-monitor friendly)
        Load += (_, __) => ResizeToWorkingArea();

        // Root layout (single column). Each row style shows different usage: AutoSize vs Percent.
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(24) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // brand header
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // heading
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // info
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // separator
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // main grid
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // footer spacer
        Controls.Add(root);

        // Header region: logo + brand + theme toggle aligned via nested layout containers
        var brandHeader = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, AutoSize = true };
        brandHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        brandHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        var brandLeft = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        var logo = new LeafLogoControl { Size = new Size(72, 48) }; // custom drawn leaf logo
        var brand = new Label { Text = "AyurCare", AutoSize = true, ForeColor = UiTheme.Colors.Foreground, Font = new Font("Segoe UI Variable Display", 26f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        brandLeft.Controls.Add(logo); brandLeft.Controls.Add(brand);
        brandHeader.Controls.Add(brandLeft, 0, 0);

        var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0) };
        _btnTheme.BaseColor = UiTheme.Colors.Foreground; _btnTheme.AccentColor = UiTheme.Colors.Accent; _btnTheme.IconFactory = c => UiTheme.IsDark ? FluentIcons.Moon(c) : FluentIcons.Sun(c);
        _btnTheme.Click += (_, __) => ToggleTheme(); // event handler (lambda)
        topBar.Controls.Add(_btnTheme);
        brandHeader.Controls.Add(topBar, 1, 0); root.Controls.Add(brandHeader, 0, 0);

        var heading = new Label { Text = "Choose your role", AutoSize = true, ForeColor = UiTheme.Colors.Foreground, Font = new Font("Segoe UI Variable Display", 22f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Top, Margin = new Padding(0, 8, 0, 8) };
        root.Controls.Add(heading, 0, 1);

        var info = new Label { AutoSize = true, ForeColor = UiTheme.Colors.Muted, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, 8), Text = string.Empty };
        root.Controls.Add(info, 0, 2);

        var sep = new Panel { Height = 1, Dock = DockStyle.Top, BackColor = UiTheme.Colors.Border }; root.Controls.Add(sep, 0, 3);

        // Two-column grid: left navigation stack + right illustration
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        root.Controls.Add(grid, 0, 4);

        // Left column: role launch buttons + about link
        var leftStack = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true, Padding = new Padding(24) };
        for (int i = 0; i < 6; i++) leftStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var tip = new ToolTip(); // central tooltip provider
        _btnAdmin.Image = FluentIcons.Admin(UiTheme.Colors.Foreground);
        _btnDoctor.Image = FluentIcons.Doctor(UiTheme.Colors.Foreground);
        _btnNurse.Image = FluentIcons.Nurse(UiTheme.Colors.Foreground);
        _btnPrefs.Image = FluentIcons.Settings(UiTheme.Colors.Foreground);
        tip.SetToolTip(_btnAdmin, "Administrator dashboard");
        tip.SetToolTip(_btnDoctor, "Doctor workspace");
        tip.SetToolTip(_btnNurse, "Nurse workspace");
        tip.SetToolTip(_btnPrefs, "Open preferences");

        ConfigureActionButton(_btnAdmin);
        ConfigureActionButton(_btnDoctor);
        ConfigureActionButton(_btnNurse);
        ConfigureActionButton(_btnPrefs);

        leftStack.Controls.Add(_btnAdmin, 0, 0);
        leftStack.Controls.Add(_btnDoctor, 0, 1);
        leftStack.Controls.Add(_btnNurse, 0, 2);
        leftStack.Controls.Add(_btnPrefs, 0, 3);

        var leftFooter = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 10, 0, 0) };
        _lnkAbout.LinkColor = UiTheme.Colors.Accent; _lnkAbout.ActiveLinkColor = UiTheme.Colors.Accent; _lnkAbout.VisitedLinkColor = UiTheme.Colors.Accent;
        _lnkAbout.LinkClicked += (_, __) => { using var dlg = new UI.AboutDialog(); dlg.ShowDialog(this); };
        leftFooter.Controls.Add(_lnkAbout);
        leftStack.Controls.Add(leftFooter, 0, 4);
        grid.Controls.Add(leftStack, 0, 0);

        // Right side: layered illustration + gradient overlay
        var illustration = new IllustrationPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        var gradientOverlay = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        gradientOverlay.Paint += (_, pe) =>
        {
            var g = pe.Graphics; var c1 = Color.FromArgb(64, UiTheme.Colors.Background); var c2 = Color.FromArgb(0, UiTheme.Colors.Background);
            using var lgb = new LinearGradientBrush(gradientOverlay.ClientRectangle, c1, c2, 90f);
            g.FillRectangle(lgb, gradientOverlay.ClientRectangle);
        };
        var rightStack = new Panel { Dock = DockStyle.Fill };
        rightStack.Controls.Add(gradientOverlay); rightStack.Controls.Add(illustration);
        grid.Controls.Add(rightStack, 1, 0);

        // Navigation events (role-specific login)
        _btnPrefs.Click += (_, __) => { using var dlg = new PreferencesForm(); dlg.ShowDialog(this); };
        _btnAdmin.Click += (_, __) => OpenLogin(UserRole.Admin);
        _btnDoctor.Click += (_, __) => OpenLogin(UserRole.Doctor);
        _btnNurse.Click += (_, __) => OpenLogin(UserRole.Nurse);

        FormClosed += (_, __) => Application.Exit(); // ensures full exit
        UiTheme.Apply(this);
    }

    private static void ConfigureActionButton(Button b)
    {
        b.Width = 360; b.Height = 60;
        b.ImageAlign = ContentAlignment.MiddleLeft;
        b.TextAlign = ContentAlignment.MiddleLeft;
        b.TextImageRelation = TextImageRelation.ImageBeforeText;
        b.Padding = new Padding(14, 10, 14, 10);
        b.Margin = new Padding(0, 10, 0, 10);
        b.AccessibleName = b.Text + " login"; // accessibility naming
    }

    private void ToggleTheme()
    {
        var next = UiTheme.IsDark ? "Light" : "Dark";
        UiTheme.SetTheme(next);
        _btnTheme.BaseColor = UiTheme.Colors.Foreground; _btnTheme.AccentColor = UiTheme.Colors.Accent; _btnTheme.IconFactory = c => UiTheme.IsDark ? FluentIcons.Moon(c) : FluentIcons.Sun(c);
        _btnAdmin.Image = FluentIcons.Admin(UiTheme.Colors.Foreground);
        _btnDoctor.Image = FluentIcons.Doctor(UiTheme.Colors.Foreground);
        _btnNurse.Image = FluentIcons.Nurse(UiTheme.Colors.Foreground);
        _btnPrefs.Image = FluentIcons.Settings(UiTheme.Colors.Foreground);
    }

    private void OpenLogin(UserRole role)
    {
        LoadingOverlay.ShowFor(this, 900, "Preparing " + role + " login...");
        using var login = new LoginForm(role);
        if (login.ShowDialog(this) == DialogResult.OK)
        {
            Hide();
            LoadingOverlay.ShowFor(this, 900, "Opening dashboard...");
            Form dashboard = role switch
            {
                UserRole.Admin => new AdminDashboard(),
                UserRole.Doctor => new DoctorDashboard(),
                UserRole.Nurse => new NurseDashboard(),
                _ => new Form()
            };
            dashboard.FormClosed += (_, __) => Show();
            dashboard.Show();
        }
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        // 
        // WelcomeForm
        // 
        ClientSize = new Size(547, 342);
        Name = "WelcomeForm";
        ResumeLayout(false);

    }

    private void ResizeToWorkingArea()
    {
        var wa = Screen.FromControl(this).WorkingArea;
        int margin = 80; int targetW = Math.Max(MinimumSize.Width, Math.Min(wa.Width - margin, 1180)); int targetH = Math.Max(MinimumSize.Height, Math.Min(wa.Height - margin, 780));
        Size = new Size(targetW, targetH); CenterToScreen();
    }

    // Custom drawn leaf logo demonstrating GraphicsPath + Bezier usage
    private sealed class LeafLogoControl : Control
    {
        public LeafLogoControl() => SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var green = Color.FromArgb(76, 175, 80); var greenLight = Color.FromArgb(129, 199, 132); var dark = Color.FromArgb(46, 125, 50);
            float w = Width, h = Height;
            using (var sb = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) g.FillEllipse(sb, w * 0.10f, h * 0.82f, w * 0.80f, h * 0.18f);
            RectangleF leftRect = new(w * 0.12f, h * 0.04f, w * 0.34f, h * 0.86f), rightRect = new(w * 0.54f, h * 0.04f, w * 0.34f, h * 0.86f);
            using var leftLeaf = BuildLeaf(leftRect); using var rightLeaf = BuildLeaf(rightRect);
            using (var m1 = new Matrix()) using (var m2 = new Matrix()) { m1.RotateAt(-18f, RectCenter(leftRect)); leftLeaf.Transform(m1); m2.RotateAt(18f, RectCenter(rightRect)); rightLeaf.Transform(m2); }
            using var lgbLeft = new LinearGradientBrush(leftRect, greenLight, green, 90f); using var lgbRight = new LinearGradientBrush(rightRect, greenLight, green, 90f); using var outline = new Pen(dark, 2f) { LineJoin = LineJoin.Round };
            g.FillPath(lgbLeft, leftLeaf); g.DrawPath(outline, leftLeaf); g.FillPath(lgbRight, rightLeaf); g.DrawPath(outline, rightLeaf);
            using (var ribPen = new Pen(Color.FromArgb(140, dark), 1.6f)) { DrawMidrib(g, leftLeaf, ribPen); DrawMidrib(g, rightLeaf, ribPen); }
            float seedY = h * 0.58f; float seedW = w * 0.22f; var seedRect = new RectangleF((w - seedW) / 2f, seedY - (h * 0.035f), seedW, h * 0.07f);
            using (var seedPath = new GraphicsPath()) { seedPath.AddArc(seedRect.X, seedRect.Y, seedRect.Height, seedRect.Height, 90, 180); seedPath.AddArc(seedRect.Right - seedRect.Height, seedRect.Y, seedRect.Height, seedRect.Height, 270, 180); seedPath.CloseFigure(); using var seedFill = new SolidBrush(Color.FromArgb(255, 193, 7)); using var seedOutline = new Pen(Color.FromArgb(230, 170, 0), 1.2f); g.FillPath(seedFill, seedPath); g.DrawPath(seedOutline, seedPath); }
        }
        private static GraphicsPath BuildLeaf(RectangleF r)
        {
            var p = new GraphicsPath(); var top = new PointF(r.X + r.Width / 2f, r.Top); var bottom = new PointF(r.X + r.Width / 2f, r.Bottom);
            var c1 = new PointF(r.Left + r.Width * 0.02f, r.Top + r.Height * 0.18f); var c2 = new PointF(r.Left + r.Width * 0.06f, r.Top + r.Height * 0.62f);
            var c3 = new PointF(r.Right - r.Width * 0.06f, r.Top + r.Height * 0.62f); var c4 = new PointF(r.Right - r.Width * 0.02f, r.Top + r.Height * 0.18f);
            p.StartFigure(); p.AddBezier(top, c1, c2, bottom); p.AddBezier(bottom, c3, c4, top); p.CloseFigure(); return p;
        }
        private static void DrawMidrib(Graphics g, GraphicsPath leaf, Pen pen)
        {
            var b = leaf.GetBounds(); var pts = new PointF[] { new(b.X + b.Width * 0.50f, b.Top + b.Height * 0.12f), new(b.X + b.Width * 0.44f, b.Top + b.Height * 0.45f), new(b.X + b.Width * 0.50f, b.Top + b.Height * 0.88f) };
            using var path = new GraphicsPath(); path.AddBezier(pts[0], pts[1], pts[1], pts[2]); g.DrawPath(pen, path);
        }
        private static PointF RectCenter(RectangleF r) => new(r.X + r.Width / 2f, r.Y + r.Height / 2f);
    }

    // Illustration Panel (unchanged core logic)
    private sealed class IllustrationPanel : Panel
    {
        public IllustrationPanel() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var cx = Width * 0.5f; var cy = Height * 0.65f;
            using (var shadow = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) g.FillEllipse(shadow, cx - 260, cy + 80, 520, 50);
            var mortarRect = new RectangleF(cx - 180, cy - 60, 360, 150);
            using (var mortar = new SolidBrush(Color.White)) g.FillEllipse(mortar, mortarRect); using (var mortarEdge = new Pen(Color.Gainsboro, 2)) g.DrawEllipse(mortarEdge, mortarRect);
            using (var pestle = new SolidBrush(Color.WhiteSmoke)) using (var pestlePen = new Pen(Color.Gainsboro, 2)) { var pr = new RectangleF(cx + 80, cy - 160, 32, 120); var m = g.Transform; var tilt = new Matrix(); tilt.RotateAt(-20, new PointF(pr.X + pr.Width / 2, pr.Y + pr.Height / 2)); g.Transform = tilt; g.FillRoundedRectangle(pestle, pr, 14); g.DrawRoundedRectangle(pestlePen, pr, 14); g.Transform = m; }
            using (var leaf = new SolidBrush(Color.FromArgb(76, 175, 80))) using (var edge = new Pen(Color.FromArgb(56, 142, 60), 1.5f)) { g.FillEllipse(leaf, cx - 50, cy - 70, 70, 34); g.DrawEllipse(edge, cx - 50, cy - 70, 70, 34); g.FillEllipse(leaf, cx + 10, cy - 90, 64, 38); g.DrawEllipse(edge, cx + 10, cy - 90, 64, 38); g.FillEllipse(leaf, cx - 110, cy - 88, 60, 36); g.DrawEllipse(edge, cx - 110, cy - 88, 60, 36); }
            using (var gold = new SolidBrush(Color.FromArgb(255, 193, 7))) using (var glass = new Pen(Color.Silver, 2)) { var b1 = new RectangleF(cx - 260, cy - 30, 72, 140); var b2 = new RectangleF(cx - 170, cy - 60, 68, 170); g.FillRectangle(gold, new RectangleF(b1.X + 8, b1.Y + 50, b1.Width - 16, b1.Height - 58)); g.FillRectangle(gold, new RectangleF(b2.X + 8, b2.Y + 50, b2.Width - 16, b2.Height - 58)); g.DrawRoundedRectangle(glass, b1, 12); g.DrawRoundedRectangle(glass, b2, 12); using var cork = new SolidBrush(Color.SandyBrown); g.FillRectangle(cork, b1.X + b1.Width / 2 - 12, b1.Y - 10, 24, 16); g.FillRectangle(cork, b2.X + b2.Width / 2 - 12, b2.Y - 10, 24, 16); }
        }
    }

    // Fluent icon factory subset
    private static class FluentIcons
    {
        private static Bitmap Make(int size, Color color, Action<Graphics, RectangleF> draw)
        { var bmp = new Bitmap(size, size); using var g = Graphics.FromImage(bmp); g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.Transparent); var rect = new RectangleF(2, 2, size - 4, size - 4); draw(g, rect); return bmp; }
        public static Bitmap Sun(Color color) => Make(22, color, (g, r) => { using var pen = new Pen(color, 2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }; float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2; float rad = r.Width * 0.22f; g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2); float rr = rad + 4; for (int i = 0; i < 8; i++) { float ang = i * 45f * (MathF.PI / 180f); var p1 = new PointF(cx + rad * MathF.Cos(ang), cy + rad * MathF.Sin(ang)); var p2 = new PointF(cx + (rr + 2) * MathF.Cos(ang), cy + (rr + 2) * MathF.Sin(ang)); g.DrawLine(pen, p1, p2); } });
        public static Bitmap Moon(Color color) => Make(22, color, (g, r) => { using var pen = new Pen(color, 2f) { LineJoin = LineJoin.Round }; var gp = new GraphicsPath(); var outer = new RectangleF(r.X + r.Width * 0.18f, r.Y + r.Height * 0.12f, r.Width * 0.62f, r.Height * 0.62f); var inner = new RectangleF(r.X + r.Width * 0.32f, r.Y + r.Height * 0.12f, r.Width * 0.62f, r.Height * 0.62f); gp.AddArc(outer, 50, 260); gp.AddArc(inner, 230, -260); gp.CloseFigure(); g.DrawPath(pen, gp); });
        public static Bitmap Admin(Color color) => Make(22, color, (g, r) => { using var pen = new Pen(color, 2f) { LineJoin = LineJoin.Round }; var head = new RectangleF(r.X + r.Width * 0.35f, r.Y + r.Height * 0.18f, r.Width * 0.30f, r.Width * 0.30f); g.DrawEllipse(pen, head); var body = new RectangleF(r.X + r.Width * 0.25f, r.Y + r.Height * 0.55f, r.Width * 0.50f, r.Height * 0.28f); g.DrawRoundedRectangle(pen, body, 6); });
        public static Bitmap Doctor(Color color) => Make(22, color, (g, r) => { using var pen = new Pen(color, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }; float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2; float s = r.Width * 0.26f; g.DrawLine(pen, cx - s, cy, cx + s, cy); g.DrawLine(pen, cx, cy - s, cx, cy + s); });
        public static Bitmap Nurse(Color color) => Make(22, color, (g, r) => { using var pen = new Pen(color, 2f) { LineJoin = LineJoin.Round }; var cap = new RectangleF(r.X + r.Width * 0.2f, r.Y + r.Height * 0.18f, r.Width * 0.6f, r.Height * 0.22f); g.DrawRoundedRectangle(pen, cap, 4); });
        public static Bitmap Settings(Color color) => Make(22, color, (g, r) => { using var pen = new Pen(color, 2f) { LineJoin = LineJoin.Round }; var center = new PointF(r.X + r.Width / 2, r.Y + r.Height / 2); float radius = r.Width * 0.28f; g.DrawEllipse(pen, center.X - radius, center.Y - radius, radius * 2, radius * 2); });
    }
}
