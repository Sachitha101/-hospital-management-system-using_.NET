using System;
using System.Drawing;
using System.Windows.Forms;

namespace Win_Forms_App.UI
{
    // Simple static help/support info window
    public sealed class HelpDialog : Form
    {
        // Labels (static content)
        private readonly Label _lblTitle = new() { Text = "Help & Support", AutoSize = true, Font = new Font("Segoe UI", 12f, FontStyle.Bold) };
        private readonly Label _lblDesc = new() { Text = "If you need assistance, contact your administrator or support.", AutoSize = true };
        private readonly Label _lblEmail = new() { Text = "Email: admin@ayurucare.local", AutoSize = true };
        private readonly Label _lblPhone = new() { Text = "Phone: +94 71 234 5678", AutoSize = true };
        private readonly Label _lblHours = new() { Text = "Hours: Mon–Fri 8:30–17:00", AutoSize = true }; // NOTE: replace special dash chars if needed

        // Action buttons
        private readonly Button _btnCopyEmail = new() { Text = "Copy email", Width = 120 };
        private readonly Button _btnCopyPhone = new() { Text = "Copy phone", Width = 120 };
        private readonly Button _btnClose = new() { Text = "Close", Width = 120, DialogResult = DialogResult.OK };

        public HelpDialog()
        {
            Text = "Help";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Nirmala UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            MinimumSize = new Size(420, 260);

            // Single column layout
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 6, AutoSize = true };
            for (int i = 0; i < 5; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // spacer flex

            // Content rows
            root.Controls.Add(_lblTitle, 0, 0);
            root.Controls.Add(_lblDesc, 0, 1);
            root.Controls.Add(_lblEmail, 0, 2);
            root.Controls.Add(_lblPhone, 0, 3);
            root.Controls.Add(_lblHours, 0, 4);

            // Button bar (right aligned via RightToLeft flow)
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
            buttons.Controls.Add(_btnClose);
            buttons.Controls.Add(_btnCopyPhone);
            buttons.Controls.Add(_btnCopyEmail);
            root.Controls.Add(buttons, 0, 5);

            Controls.Add(root);

            // Copy actions (ignore clipboard failures silently)
            _btnCopyEmail.Click += (_, __) => { try { Clipboard.SetText("admin@ayurucare.local"); } catch { } };
            _btnCopyPhone.Click += (_, __) => { try { Clipboard.SetText("+94712345678"); } catch { } };

            UiTheme.Apply(this); // theme styling
        }
    }
}
