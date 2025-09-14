// Topic Tags: UI/UX+Accessibility; Observability+Incidents
// Role: Lightweight modal progress / wait feedback to reduce perceived latency during blocking operations.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Win_Forms_App.UI;

public sealed class LoadingOverlay : Form
{
    private readonly Win11Spinner _spinner = new() { Size = new Size(72, 72) };
    private readonly Label _label = new() { AutoSize = true, ForeColor = Color.White, Font = new Font("Nirmala UI", 11f, FontStyle.Bold) };

    public LoadingOverlay(string? text = null)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ControlBox = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(30, 30, 30);
        Opacity = 0.92;
        Width = 320; Height = 200;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16) };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
        Controls.Add(layout);

        var center = new Panel { Dock = DockStyle.Fill }; center.Controls.Add(_spinner); _spinner.Anchor = AnchorStyles.None; _spinner.Location = new Point((center.Width - _spinner.Width) / 2, (center.Height - _spinner.Height) / 2);
        center.Resize += (_, __) => _spinner.Location = new Point((center.Width - _spinner.Width) / 2, (center.Height - _spinner.Height) / 2);

        _label.Text = text ?? "Loading...";
        _label.TextAlign = ContentAlignment.MiddleCenter;
        _label.Dock = DockStyle.Fill;

        layout.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 0);
        layout.Controls.Add(center, 0, 1);
        layout.Controls.Add(_label, 0, 2);
    }

    public static void ShowFor(IWin32Window owner, int durationMs = 900, string? text = null)
    {
        using var overlay = new LoadingOverlay(text);
        var t = new System.Windows.Forms.Timer { Interval = durationMs };
        t.Tick += (_, __) => { t.Stop(); overlay.Close(); };
        t.Start();
        overlay.ShowDialog(owner);
    }

    // Windows 11-like spinner (5 chasing dots)
    private sealed class Win11Spinner : Control
    {
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 }; // ~60 FPS
        private float _angle;
        private Color _dotColor = Color.White; // avoid design-time serialization warning
        public Win11Spinner()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            _timer.Tick += (_, __) => { _angle = (_angle + 3f) % 360f; Invalidate(); };
            _timer.Start();
            Size = new Size(64, 64);
        }
        public void SetDotColor(Color c) => _dotColor = c;
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            int dots = 5; float radius = Math.Min(Width, Height) * 0.33f; float cx = Width / 2f, cy = Height / 2f;
            // alphas for chasing effect (head brightest)
            int[] alphas = new[] { 255, 200, 150, 110, 80 };
            float step = 360f / dots;
            for (int i = 0; i < dots; i++)
            {
                float a = (_angle + i * step) * (MathF.PI / 180f);
                float x = cx + radius * MathF.Cos(a);
                float y = cy + radius * MathF.Sin(a);
                int size = 10;
                using var br = new SolidBrush(Color.FromArgb(alphas[i], _dotColor));
                g.FillEllipse(br, x - size / 2f, y - size / 2f, size, size);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
