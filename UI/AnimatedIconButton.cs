using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Win_Forms_App.UI
{
    // Owner-drawn icon button with hover animation (scale + color lerp)
    public sealed class AnimatedIconButton : Control
    {
        private readonly System.Windows.Forms.Timer _anim = new() { Interval = 16 }; // ~60 fps
        private float _t; // 0..1 progress to hovered state
        private bool _hovered;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<Color, Bitmap>? IconFactory { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BaseColor { get; set; } = Color.White;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentColor { get; set; } = Color.DeepSkyBlue;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float HoverScale { get; set; } = 1.05f;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float DurationMs { get; set; } = 220f;

        // Layout
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int IconLeft { get; set; } = 14;
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int IconSize { get; set; } = 20;

        public AnimatedIconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.DoubleBuffer, true);
            Size = new Size(44, 40);
            Cursor = Cursors.Hand;
            TabStop = false;
            ForeColor = SystemColors.ControlText;
            _anim.Tick += (_, __) => StepAnim();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e); _hovered = true; _anim.Start();
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e); _hovered = false; _anim.Start();
        }
        private void StepAnim()
        {
            float step = 16f / Math.Max(1f, DurationMs);
            if (_hovered) _t = Math.Min(1f, _t + step);
            else _t = Math.Max(0f, _t - step);
            if (_t <= 0f || _t >= 1f) _anim.Stop();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            // Clear background to parent to avoid ghosting
            using (var br = new SolidBrush(Parent?.BackColor ?? BackColor)) g.FillRectangle(br, ClientRectangle);

            float ease = (float)(-Math.Cos(Math.PI * _t) * 0.5 + 0.5);
            // Ensure base color is readable in both themes
            var baseCol = BaseColor.A == 0 ? UiTheme.Colors.Foreground : BaseColor;
            var color = Lerp(baseCol, AccentColor, ease);

            // Icon: fixed left alignment
            var bmp = IconFactory?.Invoke(color);
            if (bmp != null)
            {
                float scale = 1f + (HoverScale - 1f) * ease;
                int w = (int)(IconSize * scale);
                int h = (int)(IconSize * scale);
                int ix = IconLeft;
                int iy = (Height - h) / 2;
                g.DrawImage(bmp, new Rectangle(ix, iy, w, h));
            }

            // Text
            int textLeft = IconLeft + IconSize + 12;
            var textRect = new Rectangle(textLeft, 0, Width - textLeft - 8, Height);
            TextRenderer.DrawText(g, Text ?? string.Empty, Font, textRect, ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            int r = (int)(a.R + (b.R - a.R) * t);
            int g = (int)(a.G + (b.G - a.G) * t);
            int bl = (int)(a.B + (b.B - a.B) * t);
            int al = (int)(a.A + (b.A - a.A) * t);
            return Color.FromArgb(al, r, g, bl);
        }
    }
}
