using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Win_Forms_App.UI
{
    public sealed class AnimatedHeaderLabel : Label
    {
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
        private float _t;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color UnderlineColor { get; set; } = Color.FromArgb(160, 160, 220);

        public AnimatedHeaderLabel()
        {
            DoubleBuffered = true;
            AutoSize = true;
            Font = new Font("Segoe UI Variable Display", 16f, FontStyle.Bold);
            _timer.Tick += (_, __) => { _t += 0.06f; if (_t >= 1f) { _t = 1f; _timer.Stop(); } Invalidate(); };
        }

        public void Start()
        {
            _t = 0f; _timer.Start();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e); Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;

            // Compute underline width; skip if not drawable yet
            var measured = TextRenderer.MeasureText(Text ?? string.Empty, Font);
            int w = Math.Max(0, measured.Width - 6);
            int y = Math.Max(0, Height - 3);
            int h = 2;
            int seg = (int)(w * _t);
            if (seg <= 0 || h <= 0) return; // avoid 0-sized brush/rect

            using var br = new LinearGradientBrush(new Rectangle(0, y, seg, h), UnderlineColor, UiTheme.Colors.Accent, 0f);
            g.FillRectangle(br, new Rectangle(0, y, seg, h));
        }
    }
}
