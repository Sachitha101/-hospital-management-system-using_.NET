using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;

namespace Win_Forms_App;

// Patient management form: search, select, edit, delete patients
public sealed class PatientForm : Form
{
    // Db context (Patients DB)
    private readonly PatientsContext _db = new();

    // UI lists & search
    private readonly ListView _lv = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill }; // patient list
    private readonly TextBox _txtSearch = new() { Width = 220, PlaceholderText = "Search patients..." }; // search box

    // Editor fields
    private TextBox _txtName = new() { Width = 260 }; // patient name
    private NumericUpDown _numAge = new() { Minimum = 0, Maximum = 120, Width = 120, Value = 30 }; // age spinner
    private ComboBox _cmbGender = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 }; // gender dropdown
    private TextBox _txtCondition = new() { Width = 320 }; // condition summary
    private TextBox _txtNotes = new() { Multiline = true, Height = 140, Width = 420, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true }; // extra notes (not saved in model)

    // Action buttons
    private Button _btnSave = new() { Text = "Save", Tag = "primary" }; // create/update
    private Button _btnDelete = new() { Text = "Delete" }; // delete selected
    private Button _btnClose = new() { Text = "Close" }; // close form

    // Current entity reference
    private Patient? _current; // null = new
    private readonly int? _openSpecificId; // optional ID to preselect

    public PatientForm(int? patientId = null)
    {
        _openSpecificId = patientId;
        Text = "Patients";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Nirmala UI", 11f);
        MinimumSize = new Size(980, 600);

        // Root layout split (list + editor)
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        Controls.Add(root);

        // Left side: search + list
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true }; // search bar row
        bar.Controls.Add(new Label { Text = "Search:", AutoSize = true, Margin = new Padding(0,8,8,0) });
        bar.Controls.Add(_txtSearch);
        left.Controls.Add(bar, 0, 0);
        // ListView columns
        _lv.Columns.Add("ID", 60); _lv.Columns.Add("Name", 180); _lv.Columns.Add("Age", 60); _lv.Columns.Add("Gender", 80); _lv.Columns.Add("Condition", 220);
        left.Controls.Add(_lv, 0, 1);
        root.Controls.Add(left, 0, 0);

        // Right editor grid
        var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Padding = new Padding(12) };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for(int i=0;i<7;i++) editor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Field rows
        editor.Controls.Add(new Label { Text = "Name", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 0);
        editor.Controls.Add(_txtName, 1, 0);
        editor.Controls.Add(new Label { Text = "Age", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 1);
        editor.Controls.Add(_numAge, 1, 1);
        editor.Controls.Add(new Label { Text = "Gender", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 2);
        editor.Controls.Add(_cmbGender, 1, 2);
        editor.Controls.Add(new Label { Text = "Condition", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 3);
        editor.Controls.Add(_txtCondition, 1, 3);
        editor.Controls.Add(new Label { Text = "Notes", AutoSize = true, Margin = new Padding(0,8,8,8) }, 0, 4);
        editor.Controls.Add(_txtNotes, 1, 4);

        // Actions row
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft }; // buttons panel
        actions.Controls.Add(_btnClose);
        actions.Controls.Add(_btnSave);
        actions.Controls.Add(_btnDelete);
        editor.Controls.Add(actions, 0, 7); editor.SetColumnSpan(actions, 2);
        root.Controls.Add(editor, 1, 0);

        // Wire events
        Load += (_, __) => Init();
        _txtSearch.TextChanged += (_, __) => LoadPatients(_txtSearch.Text); // filter list
        _lv.SelectedIndexChanged += (_, __) => OnSelected(); // load selection
        _btnSave.Click += (_, __) => Save();
        _btnDelete.Click += (_, __) => Delete();
        _btnClose.Click += (_, __) => Close();

        UiTheme.Apply(this); // theme styling
    }

    // Initial load: genders + list + optional preselection
    private void Init()
    {
        _cmbGender.Items.Clear(); _cmbGender.Items.AddRange(new object[] { "M", "F", "Other" }); _cmbGender.SelectedIndex = 0;
        LoadPatients();
        if (_openSpecificId.HasValue) SelectPatient(_openSpecificId.Value);
    }

    // Populate list (with optional name/condition filter)
    private void LoadPatients(string? filter = null)
    {
        _lv.Items.Clear();
        var q = _db.Patients.AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter)) { var f = filter.Trim(); q = q.Where(p => p.Name.Contains(f) || p.Condition.Contains(f)); }
        foreach (var p in q.OrderBy(p => p.Name).ToList()) _lv.Items.Add(new ListViewItem(new[] { p.Id.ToString(), p.Name, p.Age.ToString(), p.Gender, p.Condition }) { Tag = p });
    }

    // Selection changed -> load fields
    private void OnSelected()
    {
        if (_lv.SelectedItems.Count == 0 || _lv.SelectedItems[0].Tag is not Patient p) { _current = null; ClearEditor(); return; }
        _current = _db.Patients.First(x => x.Id == p.Id); // attach tracked entity
        _txtName.Text = _current.Name;
        _numAge.Value = _current.Age;
        _cmbGender.SelectedItem = string.IsNullOrWhiteSpace(_current.Gender) ? "M" : _current.Gender;
        _txtCondition.Text = _current.Condition ?? string.Empty;
        _txtNotes.Text = string.Empty; // not persisted
    }

    // Reset editor fields to defaults
    private void ClearEditor()
    {
        _txtName.Text = string.Empty; _numAge.Value = 30; _cmbGender.SelectedIndex = 0; _txtCondition.Text = string.Empty; _txtNotes.Text = string.Empty; _current = null;
    }

    // Create or update record
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_txtName.Text)) { MessageBox.Show(this, "Enter name", "Patients", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        if (_current == null)
        {
            var p = new Patient { Name = _txtName.Text.Trim(), Age = (int)_numAge.Value, Gender = _cmbGender.SelectedItem?.ToString() ?? "M", Condition = _txtCondition.Text.Trim() };
            _db.Patients.Add(p); _db.SaveChanges();
            LoadPatients(_txtSearch.Text); SelectPatient(p.Id);
            MessageBox.Show(this, "Patient created", "Patients", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            _current.Name = _txtName.Text.Trim();
            _current.Age = (int)_numAge.Value;
            _current.Gender = _cmbGender.SelectedItem?.ToString() ?? "M";
            _current.Condition = _txtCondition.Text.Trim();
            _db.SaveChanges();
            LoadPatients(_txtSearch.Text); SelectPatient(_current.Id);
            MessageBox.Show(this, "Patient updated", "Patients", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // Delete selected record
    private void Delete()
    {
        if (_current == null) { MessageBox.Show(this, "Select a patient", "Patients", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show(this, $"Delete {_current.Name}?", "Patients", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            _db.Patients.Remove(_current); _db.SaveChanges();
            LoadPatients(_txtSearch.Text); ClearEditor();
            MessageBox.Show(this, "Patient deleted", "Patients", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // Programmatically select a row by ID
    private void SelectPatient(int id)
    {
        foreach (ListViewItem it in _lv.Items)
        {
            if (it.Tag is Patient p && p.Id == id) { it.Selected = true; it.Focused = true; it.EnsureVisible(); break; }
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        _db.Dispose(); // cleanup context
    }
}
