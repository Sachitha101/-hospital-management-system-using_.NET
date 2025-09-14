using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Win_Forms_App.UI
{
    public static class AppBranding
    {
        private static Icon? _icon;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Icon GetAppIcon()
        {
            if (_icon != null) return _icon;

            // New unique Fluent-like mark: two gradient leaves forming an "A" with a gold seed bar
            int size = 128;
            using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                var green = Color.FromArgb(76, 175, 80);
                var greenLight = Color.FromArgb(129, 199, 132);
                var dark = Color.FromArgb(46, 125, 50);

                RectangleF left = new(size * 0.16f, size * 0.10f, size * 0.30f, size * 0.78f);
                RectangleF right = new(size * 0.54f, size * 0.10f, size * 0.30f, size * 0.78f);

                using var leftLeaf = BuildLeaf(left);
                using var rightLeaf = BuildLeaf(right);
                using (var m1 = new Matrix())
                using (var m2 = new Matrix())
                {
                    m1.RotateAt(-18f, RectCenter(left));
                    leftLeaf.Transform(m1);
                    m2.RotateAt(18f, RectCenter(right));
                    rightLeaf.Transform(m2);
                }

                using var gradLeft = new LinearGradientBrush(left, greenLight, green, 90f);
                using var gradRight = new LinearGradientBrush(right, greenLight, green, 90f);
                using var outline = new Pen(dark, 6f) { LineJoin = LineJoin.Round };

                g.FillPath(gradLeft, leftLeaf);
                g.DrawPath(outline, leftLeaf);
                g.FillPath(gradRight, rightLeaf);
                g.DrawPath(outline, rightLeaf);

                // seed crossbar
                var gold = Color.FromArgb(255, 193, 7);
                var goldDark = Color.FromArgb(230, 170, 0);
                var r = new RectangleF(size * 0.30f, size * 0.60f, size * 0.40f, size * 0.12f);
                using var seedPath = new GraphicsPath();
                seedPath.AddArc(r.X, r.Y, r.Height, r.Height, 90, 180);
                seedPath.AddArc(r.Right - r.Height, r.Y, r.Height, r.Height, 270, 180);
                seedPath.CloseFigure();
                using var seedFill = new SolidBrush(gold);
                using var seedPen = new Pen(goldDark, 4f);
                g.FillPath(seedFill, seedPath);
                g.DrawPath(seedPen, seedPath);
            }

            IntPtr hIcon = bmp.GetHicon();
            try
            {
                _icon = (Icon)Icon.FromHandle(hIcon).Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
            return _icon!;
        }

        private static GraphicsPath BuildLeaf(RectangleF r)
        {
            var p = new GraphicsPath();
            var top = new PointF(r.X + r.Width / 2f, r.Top);
            var bottom = new PointF(r.X + r.Width / 2f, r.Bottom);
            var c1 = new PointF(r.Left + r.Width * 0.02f, r.Top + r.Height * 0.18f);
            var c2 = new PointF(r.Left + r.Width * 0.06f, r.Top + r.Height * 0.62f);
            var c3 = new PointF(r.Right - r.Width * 0.06f, r.Top + r.Height * 0.62f);
            var c4 = new PointF(r.Right - r.Width * 0.02f, r.Top + r.Height * 0.18f);
            p.StartFigure();
            p.AddBezier(top, c1, c2, bottom);
            p.AddBezier(bottom, c3, c4, top);
            p.CloseFigure();
            return p;
        }

        private static PointF RectCenter(RectangleF r) => new(r.X + r.Width / 2f, r.Y + r.Height / 2f);
    }
}
