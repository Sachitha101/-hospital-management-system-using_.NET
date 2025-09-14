using System;
using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App.Nurse
{
    public sealed class AddNurseDialog : Form
    {
        private readonly EmployeesContext _db = new();
        private readonly TextBox _full = new() { Width = 280 };
        private readonly TextBox _user = new() { Width = 220 };
        private readonly TextBox _pass = new() { Width = 220, UseSystemPasswordChar = true };
        private readonly TextBox _email = new() { Width = 280 };
        private readonly TextBox _phone = new() { Width = 180 };
        private readonly Button _ok = new() { Text = "Create", Tag = "primary" };
        private readonly Button _cancel = new() { Text = "Cancel", DialogResult = DialogResult.Cancel };

        public AddNurseDialog()
        {
            Text = "Add Nurse";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Nirmala UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; MinimumSize = new Size(520, 320);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(16) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            layout.Controls.Add(new Label { Text = "Full Name", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 0);
            layout.Controls.Add(_full, 1, 0);
            layout.Controls.Add(new Label { Text = "Username", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 1);
            layout.Controls.Add(_user, 1, 1);
            layout.Controls.Add(new Label { Text = "Password", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 2);
            layout.Controls.Add(_pass, 1, 2);
            layout.Controls.Add(new Label { Text = "Email", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 3);
            layout.Controls.Add(_email, 1, 3);
            layout.Controls.Add(new Label { Text = "Phone", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 4);
            layout.Controls.Add(_phone, 1, 4);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            bottom.Controls.Add(_ok); bottom.Controls.Add(_cancel);
            layout.Controls.Add(bottom, 0, 5); layout.SetColumnSpan(bottom, 2);

            Controls.Add(layout);

            _ok.Click += (_, __) => Save();
            UiTheme.Apply(this);
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(_user.Text) || string.IsNullOrWhiteSpace(_pass.Text))
            {
                MessageBox.Show(this, "Username and password required", "Nurses", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                var user = new AppUser
                {
                    Username = _user.Text.Trim(),
                    Password = _pass.Text,
                    FullName = _full.Text.Trim(),
                    Role = UserRole.Nurse,
                    Email = _email.Text.Trim(),
                    Phone = _phone.Text.Trim(),
                    Department = "Nursing"
                };
                _db.Users.Add(user); _db.SaveChanges();
                if (!_db.Nurses.Any(n => n.UserId == user.Id)) _db.Nurses.Add(new Data.Nurse { UserId = user.Id });
                _db.SaveChanges();
                DialogResult = DialogResult.OK; Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Save failed: " + ex.Message, "Nurses", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
