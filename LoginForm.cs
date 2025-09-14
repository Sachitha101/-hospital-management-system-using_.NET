// Topic Tags: Security+Dependencies; UI/UX+Accessibility
// Role: Role-scoped authentication form (credential capture, minimal UX friction, demo fallback). Short path security surface.
// WALKTHROUGH SUMMARY:
// - Inheritance: LoginForm : Form (custom dialog)
// - Composition: Fields for input controls (TextBox / Button) reused across helper methods
// - Encapsulation: _role influences validation; private methods hide implementation (TryLogin, MakeRoundedInput)
// - Pattern: Stacked layout using TableLayoutPanel for responsive sizing; custom RoundedPanel for clipped corners
// - Theming: UiTheme.Apply central call ensures consistent palette
// - Data Access: EF Core EmployeesContext used ad-hoc within TryLogin (using/dispose pattern)
// - Fallback Credentials: Demonstrates switch expression returning tuple (expectedUser, expectedPass)
// - Events: Lambdas for button click + LinkLabel action
// - Graphics: Custom illustration panel & logo control highlight GDI+ usage (OnPaint override, smoothing)

using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Win_Forms_App.UI;
using Win_Forms_App.Data;

namespace Win_Forms_App;

public class LoginForm : Form
{
    private readonly UserRole _role; // immutable login target role (enum gives type safety)

    // Input controls: private fields so helper methods can configure them easily
    private TextBox _txtUsername = new() { BorderStyle = BorderStyle.None, TabIndex = 0, PlaceholderText = "Username" };
    private TextBox _txtPassword = new() { UseSystemPasswordChar = true, BorderStyle = BorderStyle.None, TabIndex = 1, PlaceholderText = "Password" };
    private CheckBox _chkRemember = new() { Text = "Remember me", ForeColor = Color.White, AutoSize = true, TabIndex = 2 };
    private Button _btnLogin = new() { Text = "Login", Tag = "primary", TabIndex = 3 };
    private LinkLabel _lnkForgot = new() { Text = "Forgot Password?", LinkColor = Color.White, ActiveLinkColor = Color.White, VisitedLinkColor = Color.White, AutoSize = false, TabIndex = 4 };

    public LoginForm(UserRole role)
    {
        _role = role;
        Text = $"Login - {role}";
        StartPosition = FormStartPosition.CenterParent; // positions relative to owner
        Font = new Font("Nirmala UI", 11f);
        MinimizeBox = MaximizeBox = false; FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(940, 560);

        // Root two-column layout (left form / right illustration)
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Controls.Add(layout);

        // Left scrollable panel (better for smaller laptop heights)
        var leftScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, AutoScrollMargin = new Size(0, 16) };
        layout.Controls.Add(leftScroll, 0, 0);

        // Right visual panel (purely aesthetic)
        var right = new IllustrationPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        layout.Controls.Add(right, 1, 0);

        // Left content container (auto-size so parent scroll can react)
        var leftLayout = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(40), ColumnCount = 1, BackColor = Color.Transparent };
        leftLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        leftScroll.Controls.Add(leftLayout);

        // HERO heading & subhead (easily localizable)
        var lblWelcome = new Label { Text = "WELCOME BACK!", AutoSize = true, ForeColor = Color.White, Font = new Font("Nirmala UI", 20f, FontStyle.Bold), Margin = new Padding(0, 0, 0, 2) };
        var lblPrompt = new Label { Text = "PLEASE LOGIN TO YOUR ACCOUNT.", AutoSize = true, ForeColor = Color.White, Margin = new Padding(0, 0, 0, 12) };
        leftLayout.Controls.Add(lblWelcome); leftLayout.Controls.Add(lblPrompt);

        // Credentials field stack
        leftLayout.Controls.Add(FieldsStack());

        // Secondary actions layout (remember checkbox + login button + link)
        var actions = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 3, AutoSize = true, Margin = new Padding(0, 10, 0, 16) };
        actions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        actions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        actions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        actions.Controls.Add(_chkRemember, 0, 0);
        _btnLogin.Width = 260; _btnLogin.Height = 40; _btnLogin.TextAlign = ContentAlignment.MiddleCenter; actions.Controls.Add(_btnLogin, 0, 1);
        _lnkForgot.Width = _btnLogin.Width; _lnkForgot.TextAlign = ContentAlignment.MiddleRight; _lnkForgot.Margin = new Padding(0, 6, 0, 0); actions.Controls.Add(_lnkForgot, 0, 2);
        leftLayout.Controls.Add(actions);

        AcceptButton = _btnLogin; // Enter triggers login
        _btnLogin.Click += (_, __) => TryLogin();
        _lnkForgot.LinkClicked += (_, __) => MessageBox.Show(this, "Password reset is not configured.", "Forgot Password", MessageBoxButtons.OK, MessageBoxIcon.Information);

        UiTheme.Apply(this); // theming pass
    }

    // Creates two rounded input containers stacked vertically without gaps
    private Control FieldsStack()
    {
        int width = 360; _txtUsername.Width = width; _txtPassword.Width = width;
        var stack = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0) };
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize)); stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var userBox = MakeRoundedInput(_txtUsername); var passBox = MakeRoundedInput(_txtPassword);
        userBox.Margin = new Padding(0); passBox.Margin = new Padding(0);
        stack.Controls.Add(userBox, 0, 0); stack.Controls.Add(passBox, 0, 1); return stack;
    }

    private Control MakeRoundedInput(TextBox textBox)
    {
        var rounded = new RoundedPanel(10) { BackColor = Color.White, Padding = new Padding(14, 10, 14, 10), Margin = new Padding(0), Dock = DockStyle.Top };
        textBox.BackColor = Color.White; textBox.ForeColor = Color.Black; textBox.Dock = DockStyle.Fill; rounded.Controls.Add(textBox); return rounded;
    }

    private void TryLogin()
    {
        // Query EF Core context on-demand (short-lived context pattern)
        using var emp = new EmployeesContext();
        var username = _txtUsername.Text?.Trim() ?? string.Empty;
        var user = emp.Users.FirstOrDefault(u => u.Username == username && u.Role == _role);
        if (user != null && user.Password == _txtPassword.Text)
        {
            SettingsStore.SaveLastLogin(_role, username); DialogResult = DialogResult.OK; Close(); return;
        }

        // Demo fallback credentials (switch expression returning tuple)
        var (expectedUser, expectedPass) = _role switch
        {
            UserRole.Admin => ("ADMIN", "Admin1234"),
            UserRole.Doctor => ("DOCTOR", "Doctor1234"),
            UserRole.Nurse => ("NURSE", "Nurse1234"),
            _ => (string.Empty, string.Empty)
        };

        var userInput = _txtUsername.Text?.Trim() ?? string.Empty;
        if (string.Equals(userInput, expectedUser, System.StringComparison.OrdinalIgnoreCase) && _txtPassword.Text == expectedPass)
        {
            SettingsStore.SaveLastLogin(_role, userInput); DialogResult = DialogResult.OK; Close();
        }
        else
        {
            MessageBox.Show(this, "Invalid credentials", "Login", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Inner panel that clips its region to a rounded rectangle (GDI+) – demonstrates custom control & Region usage
    private sealed class RoundedPanel : Panel
    {
        private readonly int _cornerRadius;
        public RoundedPanel(int cornerRadius = 8) { _cornerRadius = cornerRadius; DoubleBuffered = true; }
        protected override void OnResize(System.EventArgs eventargs)
        { base.OnResize(eventargs); using var path = RoundedPath(ClientRectangle, _cornerRadius); Region = new Region(path); }
        protected override void OnPaintBackground(PaintEventArgs e)
        { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using var br = new SolidBrush(BackColor); e.Graphics.FillPath(br, RoundedPath(ClientRectangle, _cornerRadius)); }
        private static GraphicsPath RoundedPath(Rectangle r, int radius)
        {
            int d = radius * 2; var gp = new GraphicsPath(); gp.StartFigure();
            gp.AddArc(r.X, r.Y, d, d, 180, 90); gp.AddArc(r.Right - d, r.Y, d, d, 270, 90); gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90); gp.CloseFigure(); return gp;
        }
    }

    // Simple drawn logo (unused visually here but kept as example of custom drawing)
    private sealed class LogoControl : Control
    {
        public LogoControl() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var green = Color.FromArgb(76, 175, 80); var dark = Color.FromArgb(56, 142, 60);
            var bowl = new Rectangle(4, Height - 18, Width - 8, 12);
            using (var br = new SolidBrush(Color.White)) g.FillEllipse(br, bowl);
            using (var sb = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(sb, new Rectangle(bowl.X, bowl.Bottom - 2, bowl.Width, 6));
            using var leafBr = new SolidBrush(green); using var leafPen = new Pen(dark, 1.5f);
            var leaf1 = new PointF(Width / 2f - 6, Height - 22); var leaf2 = new PointF(Width / 2f + 4, Height - 20);
            g.FillEllipse(leafBr, leaf1.X - 10, leaf1.Y - 16, 18, 28); g.DrawEllipse(leafPen, leaf1.X - 10, leaf1.Y - 16, 18, 28);
            g.FillEllipse(leafBr, leaf2.X, leaf2.Y - 18, 18, 30); g.DrawEllipse(leafPen, leaf2.X, leaf2.Y - 18, 18, 30);
        }
    }

    // Illustration panel (right half) – heavy GDI+ drawing showcasing transformations and layering
    private sealed class IllustrationPanel : Panel
    {
        public IllustrationPanel() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var cx = Width * 0.55f; var cy = Height * 0.62f;
            using (var shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillEllipse(shadow, cx - 220, cy + 60, 460, 40);
            var mortarRect = new RectangleF(cx - 140, cy - 40, 280, 120);
            using (var mortarBrush = new SolidBrush(Color.White)) g.FillEllipse(mortarBrush, mortarRect); using (var mortarEdge = new Pen(Color.Gainsboro, 2)) g.DrawEllipse(mortarEdge, mortarRect);
            using (var pestleBrush = new SolidBrush(Color.WhiteSmoke)) using (var pestlePen = new Pen(Color.Gainsboro, 2)) { var pestle = new RectangleF(cx + 40, cy - 110, 28, 90); var matrix = g.Transform; var tilt = new Matrix(); tilt.RotateAt(-20, new PointF(pestle.X + pestle.Width / 2, pestle.Y + pestle.Height / 2)); g.Transform = tilt; g.FillRoundedRectangle(pestleBrush, pestle, 12); g.DrawRoundedRectangle(pestlePen, pestle, 12); g.Transform = matrix; }
            using (var leaf = new SolidBrush(Color.FromArgb(76, 175, 80))) using (var leafEdge = new Pen(Color.FromArgb(56, 142, 60), 1)) { g.FillEllipse(leaf, cx - 40, cy - 40, 60, 28); g.DrawEllipse(leafEdge, cx - 40, cy - 40, 60, 28); g.FillEllipse(leaf, cx + 10, cy - 60, 50, 32); g.DrawEllipse(leafEdge, cx + 10, cy - 60, 50, 32); g.FillEllipse(leaf, cx - 90, cy - 55, 56, 34); g.DrawEllipse(leafEdge, cx - 90, cy - 55, 56, 34); }
            var gold = Color.FromArgb(255, 193, 7);
            using (var glassPen = new Pen(Color.Silver, 2)) using (var goldBr = new SolidBrush(gold)) { var b1 = new RectangleF(cx - 220, cy - 30, 60, 110); var b2 = new RectangleF(cx - 150, cy - 50, 56, 130); g.FillRectangle(goldBr, new RectangleF(b1.X + 6, b1.Y + 40, b1.Width - 12, b1.Height - 46)); g.FillRectangle(goldBr, new RectangleF(b2.X + 6, b2.Y + 40, b2.Width - 12, b2.Height - 46)); g.DrawRoundedRectangle(glassPen, b1, 10); g.DrawRoundedRectangle(glassPen, b2, 10); using var cork = new SolidBrush(Color.SandyBrown); g.FillRectangle(cork, b1.X + b1.Width / 2 - 10, b1.Y - 8, 20, 14); g.FillRectangle(cork, b2.X + b2.Width / 2 - 10, b2.Y - 8, 20, 14); }
            // scattered leaves
            using (var leaf = new SolidBrush(Color.FromArgb(76, 175, 80))) using (var leafEdge = new Pen(Color.FromArgb(56, 142, 60), 1)) { void L(float x, float y, float w, float h) { g.FillEllipse(leaf, x, y, w, h); g.DrawEllipse(leafEdge, x, y, w, h); } L(cx - 190, cy + 20, 24, 12); L(cx - 120, cy + 40, 28, 14); L(cx - 70, cy + 10, 22, 11); }
        }
    }
}

// Reusable graphics extension helpers (Rounded rectangles) – extension methods on Graphics
internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics g, Brush b, RectangleF rect, int radius)
    { using var path = BuildRoundedPath(rect, radius); g.FillPath(b, path); }
    public static void DrawRoundedRectangle(this Graphics g, Pen p, RectangleF rect, int radius)
    { using var path = BuildRoundedPath(rect, radius); g.DrawPath(p, path); }
    private static GraphicsPath BuildRoundedPath(RectangleF r, int radius)
    {
        float d = radius * 2f; var path = new GraphicsPath(); path.StartFigure();
        path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90); path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90); path.CloseFigure(); return path;
    }
}
