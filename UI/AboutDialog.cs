// Topic Tags: Docs+Onboarding; Release+Governance
// Role: Displays version & vendor info aiding support and user orientation.

using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;

namespace Win_Forms_App.UI
{
    public sealed class AboutDialog : Form
    {
        public AboutDialog()
        {
            Text = "About";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Nirmala UI", 11f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            AutoSize = true;

            var name = Application.ProductName;
            var version = FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).FileVersion ?? Application.ProductVersion;
            var vendor = "AyurCare";
            var copy = $"© {System.DateTime.Now:yyyy} {vendor}";

            var logo = AppBranding.GetAppIcon();
            var pic = new PictureBox { Image = logo?.ToBitmap(), SizeMode = PictureBoxSizeMode.StretchImage, Width = 64, Height = 64, Margin = new Padding(8) };

            var lblName = new Label { Text = name, AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
            var lblVer = new Label { Text = $"Version {version}", AutoSize = true };
            var lblCopy = new Label { Text = copy, AutoSize = true };
            var link = new LinkLabel { Text = "Privacy Policy", AutoSize = true };
            link.Links.Add(0, link.Text.Length, "https://example.com/privacy");
            link.LinkClicked += (_, e) => { try { System.Diagnostics.Process.Start(new ProcessStartInfo(e.Link.LinkData?.ToString() ?? "") { UseShellExecute = true }); } catch { } };

            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Tag = "primary" };

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.Controls.Add(pic, 0, 0); grid.SetRowSpan(pic, 3);
            grid.Controls.Add(lblName, 1, 0);
            grid.Controls.Add(lblVer, 1, 1);
            grid.Controls.Add(lblCopy, 1, 2);
            grid.Controls.Add(link, 1, 3);
            var bottom = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true };
            bottom.Controls.Add(ok);

            var host = new Panel { Dock = DockStyle.Fill };
            host.Controls.Add(grid);
            host.Controls.Add(bottom);
            Controls.Add(host);

            AcceptButton = ok;
            UiTheme.Apply(this);
        }
    }
}
