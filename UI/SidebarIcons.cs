using System.Drawing;
using System.Drawing.Drawing2D;

namespace Win_Forms_App.UI
{
    public static class SidebarIcons
    {
        // Helper to create a square bitmap and draw with antialias
        private static Bitmap Make(int size, Color color, System.Action<Graphics, Rectangle> draw)
        {
            var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var r = new Rectangle(2, 2, size - 4, size - 4);
            using var pen = new Pen(color, 2);
            draw(g, r);
            return bmp;
        }

        public static Bitmap Dashboard(Color c) => Make(20, c, (g, r) =>
        {
            // 4 tiles
            int m = 3; int w = (r.Width - m) / 2; int h = (r.Height - m) / 2;
            using var br = new SolidBrush(c);
            g.FillRounded(br, new Rectangle(r.X, r.Y, w, h), 4);
            g.FillRounded(br, new Rectangle(r.X + w + m, r.Y, w, h), 4);
            g.FillRounded(br, new Rectangle(r.X, r.Y + h + m, w, h), 4);
            g.FillRounded(br, new Rectangle(r.X + w + m, r.Y + h + m, w, h), 4);
        });

        public static Bitmap Patients(Color c) => Make(20, c, (g, r) =>
        {
            using var pen = new Pen(c, 2);
            g.DrawEllipse(pen, new Rectangle(r.X + 4, r.Y, r.Width - 8, r.Height / 2 - 2));
            g.DrawArc(pen, new Rectangle(r.X + 2, r.Y + r.Height / 2 - 2, r.Width - 4, r.Height / 2 + 2), 20, 140);
        });

        public static Bitmap DietPlans(Color c) => Make(20, c, (g, r) =>
        {
            using var pen = new Pen(c, 2);
            // bowl
            g.DrawArc(pen, new Rectangle(r.X, r.Y + r.Height / 2, r.Width, r.Height / 2), 0, 180);
            // leaf
            g.DrawEllipse(pen, new Rectangle(r.X + r.Width / 3, r.Y + 2, r.Width / 3, r.Height / 3));
        });

        public static Bitmap MealTracker(Color c) => Make(20, c, (g, r) =>
        {
            using var pen = new Pen(c, 2);
            g.DrawRectangle(pen, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 10));
            g.DrawLine(pen, new Point(r.X + 6, r.Y + r.Height / 2), new Point(r.Right - 6, r.Y + r.Height / 2));
            g.DrawLine(pen, new Point(r.X + 10, r.Y + 6), new Point(r.X + 10, r.Bottom - 10));
        });

        public static Bitmap Appointments(Color c) => Make(20, c, (g, r) =>
        {
            using var pen = new Pen(c, 2);
            // calendar
            g.DrawRectangle(pen, new Rectangle(r.X + 2, r.Y + 5, r.Width - 4, r.Height - 7));
            g.DrawLine(pen, new Point(r.X + 2, r.Y + 10), new Point(r.Right - 2, r.Y + 10));
            // clock
            g.DrawEllipse(pen, new Rectangle(r.X + r.Width / 2 - 5, r.Y + r.Height / 2, 10, 10));
            g.DrawLine(pen, new Point(r.X + r.Width / 2, r.Y + r.Height / 2 + 5), new Point(r.X + r.Width / 2, r.Y + r.Height / 2));
            g.DrawLine(pen, new Point(r.X + r.Width / 2, r.Y + r.Height / 2 + 5), new Point(r.X + r.Width / 2 + 3, r.Y + r.Height / 2 + 5));
        });

        public static Bitmap Logout(Color c) => Make(20, c, (g, r) =>
        {
            using var pen = new Pen(c, 2);
            g.DrawRectangle(pen, new Rectangle(r.X + 2, r.Y + 4, r.Width - 10, r.Height - 8));
            g.DrawLine(pen, new Point(r.Right - 6, r.Y + r.Height / 2), new Point(r.Right - 2, r.Y + r.Height / 2));
            g.DrawLine(pen, new Point(r.Right - 6, r.Y + r.Height / 2), new Point(r.Right - 10, r.Y + r.Height / 2 - 4));
            g.DrawLine(pen, new Point(r.Right - 6, r.Y + r.Height / 2), new Point(r.Right - 10, r.Y + r.Height / 2 + 4));
        });

        public static Bitmap Bell(Color c) => Make(20, c, (g, r) =>
        {
            using var pen = new Pen(c, 2);
            // bell dome
            g.DrawArc(pen, new Rectangle(r.X + 3, r.Y + 4, r.Width - 6, r.Height - 8), 200, 140);
            // body
            g.DrawLine(pen, new Point(r.X + 6, r.Y + r.Height - 8), new Point(r.Right - 6, r.Y + r.Height - 8));
            // clapper
            g.DrawEllipse(pen, new Rectangle(r.X + r.Width / 2 - 2, r.Bottom - 10, 4, 4));
            // hanger
            g.DrawLine(pen, new Point(r.X + r.Width / 2, r.Y + 2), new Point(r.X + r.Width / 2, r.Y + 6));
        });
    }

    internal static class GraphicsFillRoundedExt
    {
        public static void FillRounded(this Graphics g, Brush b, Rectangle r, int radius)
        {
            int d = radius * 2;
            using var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            g.FillPath(b, path);
        }
    }
}
