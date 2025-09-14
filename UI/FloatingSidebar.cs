using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Win_Forms_App.UI
{
    // Rounded, shadowed left-docked sidebar panel to achieve a floating dock feel
    public sealed class FloatingSidebar : Panel
    {
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CornerRadius { get; set; } = 14;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ShadowSize { get; set; } = 12;

        public FloatingSidebar()
        {
            DoubleBuffered = true;
            Padding = new Padding(0, 8, 0, 8);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.Colors.Background;
            Width = 240;
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            using var path = RoundedPath(new Rectangle(0, 0, Width, Height), CornerRadius);
            Region = new Region(path);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using var br = new SolidBrush(UiTheme.Colors.Surface);
            using var pen = new Pen(UiTheme.Colors.Border);
            var rect = new Rectangle(4, 6, Width - 8, Height - 12);
            g.FillRoundedRectangle(rect, 12, br);
            g.DrawRoundedRectangle(rect, 12, pen);
        }

        private static GraphicsPath RoundedPath(Rectangle r, int radius)
        {
            int d = radius * 2;
            var gp = new GraphicsPath();
            gp.StartFigure();
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }
    }

    internal static class GraphicsExtensions
    {
        public static void FillRoundedRectangle(this Graphics g, Rectangle r, int radius, Brush brush)
        {
            using var path = Rounded(r, radius);
            g.FillPath(brush, path);
        }
        public static void DrawRoundedRectangle(this Graphics g, Rectangle r, int radius, Pen pen)
        {
            using var path = Rounded(r, radius);
            g.DrawPath(pen, path);
        }
        private static System.Drawing.Drawing2D.GraphicsPath Rounded(Rectangle r, int radius)
        {
            int d = radius * 2; var gp = new System.Drawing.Drawing2D.GraphicsPath();
            gp.StartFigure(); gp.AddArc(r.X, r.Y, d, d, 180, 90); gp.AddArc(r.Right - d, r.Y, d, d, 270, 90); gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90); gp.CloseFigure(); return gp;
        }
    }
}
