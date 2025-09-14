// Topic Tags: Security+Dependencies; Data+Migrations
// Role: Employee (user) administration: CRUD, role assignment, CSV export – core identity management surface.
// WALKTHROUGH SUMMARY:
// - Combines ListView master + editable detail form (master-detail pattern).
// - CRUD operations with EF Core context; role-specific linking rows (Nurses / Doctors) maintained in EnsureRoleRow.
// - Search filter uses Contains over multiple fields (simple LIKE behavior).
// - ExportCsv: builds CSV manually with proper escaping (quotes + commas).
// - UI composition: TableLayoutPanel for two-column layout; FlowLayoutPanels for actions.
// - Defensive try/catch: each persistence action displays user-friendly feedback.

using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

public class EmployeeForm : Form
{
    private readonly EmployeesContext _db = new(); // shared context for form lifetime

    // Master list + search
    private readonly ListView _lv = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
    private readonly TextBox _txtSearch = new() { Width = 220, PlaceholderText = "Search employees..." };

    // Editor controls (fields so Save / OnSelected access them)
    private TextBox _txtUsername = new() { Width = 240 };
    private TextBox _txtPassword = new() { Width = 240, UseSystemPasswordChar = true };
    private TextBox _txtFullName = new() { Width = 340 };
    private TextBox _txtDepartment = new() { Width = 240 };
    private TextBox _txtPhone = new() { Width = 200 };
    private TextBox _txtEmail = new() { Width = 280 };
    private ComboBox _cmbRole = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };

    // Action buttons
    private Button _btnNew = new() { Text = "New" };
    private Button _btnSave = new() { Text = "Save", Tag = "primary" };
    private Button _btnDelete = new() { Text = "Delete" };
    private Button _btnResetPwd = new() { Text = "Reset Password" };
    private Button _btnExport = new() { Text = "Export CSV" };
    private Button _btnClose = new() { Text = "Close", DialogResult = DialogResult.Cancel };

    private AppUser? _current; // tracked entity loaded for editing

    public EmployeeForm()
    {
        Text = "Employees"; StartPosition = FormStartPosition.CenterParent; Font = new Font("Nirmala UI", 11f); MinimumSize = new Size(1000, 620);

        // Root layout (two columns: list + editor)
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        Controls.Add(root);

        // Left side (search + list)
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize)); left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        bar.Controls.Add(new Label { Text = "Search:", AutoSize = true, Margin = new Padding(0, 8, 8, 0) }); bar.Controls.Add(_txtSearch); bar.Controls.Add(_btnExport);
        left.Controls.Add(bar, 0, 0);
        _lv.Columns.Add("ID", 60); _lv.Columns.Add("Username", 140); _lv.Columns.Add("Full Name", 160); _lv.Columns.Add("Role", 80); _lv.Columns.Add("Department", 120); _lv.Columns.Add("Phone", 120); _lv.Columns.Add("Email", 200);
        left.Controls.Add(_lv, 0, 1); root.Controls.Add(left, 0, 0);

        // Right editor grid
        var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 10, Padding = new Padding(12) };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 9; i++) editor.RowStyles.Add(new RowStyle(SizeType.AutoSize)); editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editor.Controls.Add(new Label { Text = "Username", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 0); editor.Controls.Add(_txtUsername, 1, 0);
        editor.Controls.Add(new Label { Text = "Password", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 1); editor.Controls.Add(_txtPassword, 1, 1);
        editor.Controls.Add(new Label { Text = "Full Name", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 2); editor.Controls.Add(_txtFullName, 1, 2);
        editor.Controls.Add(new Label { Text = "Role", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 3); editor.Controls.Add(_cmbRole, 1, 3);
        editor.Controls.Add(new Label { Text = "Department", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 4); editor.Controls.Add(_txtDepartment, 1, 4);
        editor.Controls.Add(new Label { Text = "Phone", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 5); editor.Controls.Add(_txtPhone, 1, 5);
        editor.Controls.Add(new Label { Text = "Email", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 6); editor.Controls.Add(_txtEmail, 1, 6);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        actions.Controls.Add(_btnClose); actions.Controls.Add(_btnSave); actions.Controls.Add(_btnDelete); actions.Controls.Add(_btnResetPwd); actions.Controls.Add(_btnNew);
        editor.Controls.Add(actions, 0, 9); editor.SetColumnSpan(actions, 2); root.Controls.Add(editor, 1, 0);

        // Events
        Load += (_, __) => Init();
        _btnNew.Click += (_, __) => NewUser();
        _btnSave.Click += (_, __) => Save();
        _btnDelete.Click += (_, __) => Delete();
        _btnResetPwd.Click += (_, __) => ResetPwd();
        _btnExport.Click += (_, __) => ExportCsv();
        _txtSearch.TextChanged += (_, __) => LoadUsers(_txtSearch.Text);
        _lv.SelectedIndexChanged += (_, __) => OnSelected();

        UiTheme.Apply(this);
    }

    private void Init()
    {
        _cmbRole.Items.Clear(); _cmbRole.Items.AddRange(new object[] { UserRole.Admin, UserRole.Doctor, UserRole.Nurse }); _cmbRole.SelectedItem = UserRole.Nurse; LoadUsers();
    }

    private void LoadUsers(string? filter = null)
    {
        _lv.Items.Clear(); var q = _db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter)) { var f = filter.Trim(); q = q.Where(u => u.Username.Contains(f) || (u.FullName ?? "").Contains(f) || (u.Department ?? "").Contains(f) || (u.Email ?? "").Contains(f)); }
        foreach (var u in q.OrderBy(u => u.Username).ToList()) _lv.Items.Add(new ListViewItem(new[] { u.Id.ToString(), u.Username, u.FullName ?? string.Empty, u.Role.ToString(), u.Department ?? string.Empty, u.Phone ?? string.Empty, u.Email ?? string.Empty }) { Tag = u });
    }

    private void OnSelected()
    {
        if (_lv.SelectedItems.Count == 0) { _current = null; ClearEditor(); return; }
        if (_lv.SelectedItems[0].Tag is not AppUser u) return; _current = _db.Users.First(x => x.Id == u.Id); // attach tracked entity
        _txtUsername.Text = _current.Username; _txtPassword.Text = _current.Password; _txtFullName.Text = _current.FullName ?? string.Empty; _cmbRole.SelectedItem = _current.Role; _txtDepartment.Text = _current.Department ?? string.Empty; _txtPhone.Text = _current.Phone ?? string.Empty; _txtEmail.Text = _current.Email ?? string.Empty;
    }

    private void ClearEditor()
    { _txtUsername.Text = string.Empty; _txtPassword.Text = string.Empty; _txtFullName.Text = string.Empty; _cmbRole.SelectedItem = UserRole.Nurse; _txtDepartment.Text = string.Empty; _txtPhone.Text = string.Empty; _txtEmail.Text = string.Empty; }

    private void NewUser() { _current = null; ClearEditor(); _txtUsername.Focus(); }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_txtUsername.Text)) { MessageBox.Show(this, "Enter username", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        if (_current == null)
        {
            var user = new AppUser { Username = _txtUsername.Text.Trim(), Password = _txtPassword.Text, FullName = _txtFullName.Text.Trim(), Role = (UserRole)_cmbRole.SelectedItem!, Department = _txtDepartment.Text.Trim(), Phone = _txtPhone.Text.Trim(), Email = _txtEmail.Text.Trim() };
            try
            {
                _db.Users.Add(user); _db.SaveChanges(); EnsureRoleRow(user, null, user.Role); LoadUsers(_txtSearch.Text); SelectUser(user.Id);
                MessageBox.Show(this, "Employee created", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "Save failed: " + ex.Message, "Employees", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
        else
        {
            try
            {
                var before = _current.Role; _current.Username = _txtUsername.Text.Trim(); _current.Password = _txtPassword.Text; _current.FullName = _txtFullName.Text.Trim(); _current.Role = (UserRole)_cmbRole.SelectedItem!; _current.Department = _txtDepartment.Text.Trim(); _current.Phone = _txtPhone.Text.Trim(); _current.Email = _txtEmail.Text.Trim();
                _db.SaveChanges(); EnsureRoleRow(_current, before, _current.Role); LoadUsers(_txtSearch.Text); SelectUser(_current.Id);
                MessageBox.Show(this, "Employee updated", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "Update failed: " + ex.Message, "Employees", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }

    private void EnsureRoleRow(AppUser user, UserRole? before, UserRole after)
    {
        if (before == after) return; // only adjust linking entities when role changed
        if (before == UserRole.Nurse) { var n = _db.Nurses.FirstOrDefault(x => x.UserId == user.Id); if (n != null) _db.Nurses.Remove(n); }
        else if (before == UserRole.Doctor) { var d = _db.Doctors.FirstOrDefault(x => x.UserId == user.Id); if (d != null) _db.Doctors.Remove(d); }
        if (after == UserRole.Nurse) { if (!_db.Nurses.Any(x => x.UserId == user.Id)) _db.Nurses.Add(new Data.Nurse { UserId = user.Id }); }
        else if (after == UserRole.Doctor) { if (!_db.Doctors.Any(x => x.UserId == user.Id)) _db.Doctors.Add(new Data.Doctor { UserId = user.Id }); }
        _db.SaveChanges();
    }

    private void Delete()
    {
        if (_current == null) { MessageBox.Show(this, "Select an employee", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show(this, $"Delete {_current.Username}?", "Employees", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            try { _db.Users.Remove(_current); _db.SaveChanges(); _current = null; LoadUsers(_txtSearch.Text); ClearEditor(); MessageBox.Show(this, "Employee deleted", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch (Exception ex) { MessageBox.Show(this, "Delete failed: " + ex.Message, "Employees", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }

    private void ResetPwd()
    { if (_current == null) { MessageBox.Show(this, "Select an employee", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Information); return; } var pwd = Prompt.Input("New password", _current.Password); if (string.IsNullOrWhiteSpace(pwd)) return; _current.Password = pwd; _db.SaveChanges(); MessageBox.Show(this, "Password updated", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Information); }

    private void ExportCsv()
    {
        try
        {
            using var sfd = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*", FileName = "employees.csv" }; if (sfd.ShowDialog(this) != DialogResult.OK) return;
            var sb = new StringBuilder(); sb.AppendLine("Id,Username,FullName,Role,Department,Phone,Email");
            string Esc(string? s) { s ??= string.Empty; s = s.Replace("\"", "\"\""); if (s.Contains(',') || s.Contains('"') || s.Contains('\n') || s.Contains('\r')) return "\"" + s + "\""; return s; }
            foreach (var u in _db.Users.OrderBy(u => u.Username)) sb.AppendLine(string.Join(',', new[] { u.Id.ToString(), Esc(u.Username), Esc(u.FullName), Esc(u.Role.ToString()), Esc(u.Department), Esc(u.Phone), Esc(u.Email) }));
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8); MessageBox.Show(this, "Exported", "Employees", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, "Export failed: " + ex.Message, "Employees", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void SelectUser(int id)
    { foreach (ListViewItem it in _lv.Items) if (it.Tag is AppUser u && u.Id == id) { it.Selected = true; it.Focused = true; it.EnsureVisible(); break; } }

    // Simple inline input dialog (kept local to avoid cluttering global namespace)
    private static class Prompt
    {
        public static string Input(string title, string? value = null)
        {
            using var f = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, Font = new Font("Nirmala UI", 10f), FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, MinimumSize = new Size(380, 160) };
            var txt = new TextBox { Text = value ?? string.Empty, Dock = DockStyle.Fill };
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 90 };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90 };
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true }; bottom.Controls.Add(ok); bottom.Controls.Add(cancel);
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(12) }; grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); grid.RowStyles.Add(new RowStyle(SizeType.AutoSize)); grid.Controls.Add(txt, 0, 0); grid.Controls.Add(bottom, 0, 1);
            f.AcceptButton = ok; f.CancelButton = cancel; f.Controls.Add(grid); UiTheme.Apply(f); return f.ShowDialog() == DialogResult.OK ? txt.Text : string.Empty;
        }
    }
}
