// Topic Tags: Architecture+Domain Logic; Observability+Incidents
// Role: Nurse operational console (patients, vitals, diet intake, notifications) – core data capture + live updates.
// WALKTHROUGH SUMMARY:
// - Inheritance: NurseDashboard : Form (custom window)
// - State enum: NurseView drives view switching (mini state machine)
// - Composition: Retains DbContexts + many WinForms controls as private fields
// - Timer polling: _liveTimer for pseudo real-time updates (hash sets track new IDs)
// - LINQ usage: Filtering, ordering, projection (Take, Where, OrderBy...) for patient & appointment datasets
// - Event model: Lambdas subscribed to Click / SelectedIndexChanged / Tick to react
// - Separation: BuildX methods construct each view lazily to reduce initial load
// - Theming: UiTheme.Apply after swapping views ensures consistent styling
// - Defensive coding: try/catch in LiveRefresh to avoid UI crash on transient data errors

using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;
using System.Linq;
using System.Collections.Generic;
using System.Media;

namespace Win_Forms_App;

public class NurseDashboard : Form
{
    // Data sources (EF Core). Direct instantiation (no DI container) fits small WinForms scope.
    private readonly PatientsContext _patients = new();
    private readonly DietPlansContext _diet = new(); // legacy diet context still shared (doctor uses DietContext elsewhere)

    // Enum improves clarity over string literals for current view
    private enum NurseView { Patients, Appointments, DietTools, Notifications }
    private NurseView _view = NurseView.Patients;

    // Layout + brand components
    private readonly Panel _header = new() { Dock = DockStyle.Top, Height = 64 };
    private readonly AnimatedHeaderLabel _brand = new() { Text = "Nurses" }; // animated underline label
    private readonly FlowLayoutPanel _headerRight = new() { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.LeftToRight }; // reserved for future actions

    private readonly FlowLayoutPanel _ribbon = new() { Dock = DockStyle.Top, Height = 44, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Tag = "surface" }; // dynamic context bar
    private readonly Panel _content = new() { Dock = DockStyle.Fill }; // view host
    private readonly FloatingSidebar _sidebar = new() { Dock = DockStyle.Left, Width = 220 }; // animated icon buttons

    // Helper builds a consistent animated icon button (factory pattern)
    private AnimatedIconButton IconBtn(string text, Func<Color, Bitmap> icon)
    {
        return new AnimatedIconButton
        {
            Width = _sidebar.Width - 16,
            Height = 44,
            IconFactory = icon,
            BaseColor = UiTheme.Colors.Muted,
            AccentColor = RoleUi.GetAccent("Nurse"),
            HoverScale = 1.02f,
            Margin = new Padding(8, 4, 8, 4),
            Text = text,
            ForeColor = UiTheme.Colors.Foreground
        };
    }

    // Shared list & detail controls (persisted across view switches)
    private readonly TextBox _txtSearch = new() { Width = 320, PlaceholderText = "Search patients" };
    private readonly ListBox _lbConditions = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ListView _lvPatients = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
    private readonly ListView _lvAppts = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private readonly ListView _lvVitals = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private readonly ListView _lvRx = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private Shared.MedicalHistoryPanel _history = new(); // composition reuse

    // Diet tools controls
    private readonly ComboBox _cmbDietPatient = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly DateTimePicker _dietDate = new() { Format = DateTimePickerFormat.Short };
    private readonly Button _btnOpenDietMonitor = new() { Text = "Open Diet Monitor", Tag = "primary" };
    private readonly Button _btnOpenDietIntake = new() { Text = "Log Diet Intake" };

    // Ribbon action button (contextual)
    private Button _btnRecordVitals = new() { Text = "Record Vitals" };

    // Notifications & live update bookkeeping
    private readonly ListView _lvNotifications = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private readonly List<(System.DateTime When, string Type, string Message)> _notifications = new();
    private int _unread; // unread count for window title badge
    private readonly System.Windows.Forms.Timer _liveTimer = new() { Interval = 6000 }; // 6s polling
    private HashSet<int> _lastApptIds = new(); // track seen appointments
    private HashSet<int> _lastDietEntryIds = new(); // track seen diet entries

    public NurseDashboard()
    {
        Text = "AyurCare - Nurse";
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Nirmala UI", 11f);
        MinimumSize = new Size(1100, 720);
        WindowState = FormWindowState.Maximized;

        BuildHeader();
        BuildSidebar();
        BuildRibbon();

        // Dock order matters (Fill added before top bars => occupies remainder)
        Controls.Add(_content);
        Controls.Add(_ribbon);
        Controls.Add(_sidebar);
        Controls.Add(_header);

        UiTheme.Apply(this);
        _brand.Start(); // start underline animation

        // Load event: initial dataset + view + live polling
        Load += (_, __) => { LoadConditions(); LoadPatients(); ShowView(NurseView.Patients); StartLive(); };
        _liveTimer.Tick += (_, __) => LiveRefresh();
    }

    private void StartLive() => _liveTimer.Start();

    // Polling loop: detects newly added domain rows, highlights & pushes notifications
    private void LiveRefresh()
    {
        try
        {
            var today = System.DateTime.Today;
            var appts = _patients.Appointments.Where(a => a.StartsAt.Date == today).OrderBy(a => a.StartsAt).Take(300).ToList();
            var newAppts = appts.Where(a => !_lastApptIds.Contains(a.Id)).ToList();
            if (newAppts.Count > 0)
            {
                foreach (var a in newAppts)
                {
                    var p = _patients.Patients.FirstOrDefault(x => x.Id == a.PatientId);
                    PushNotification("Appointment", $"{a.StartsAt:HH:mm} - {(p?.Name ?? ("Patient #" + a.PatientId))}");
                }
                if (_view == NurseView.Appointments || _view == NurseView.Patients) LoadAppointmentsList();
                SystemSounds.Asterisk.Play();
            }
            _lastApptIds = appts.Select(a => a.Id).ToHashSet();

            var dietEntries = _diet.DietEntries.Where(d => d.SubmittedToDoctor).OrderByDescending(d => d.Date).Take(400).ToList();
            var newDiet = dietEntries.Where(d => !_lastDietEntryIds.Contains(d.Id)).ToList();
            if (newDiet.Count > 0)
            {
                foreach (var d in newDiet)
                {
                    var p = _patients.Patients.FirstOrDefault(x => x.Id == d.PatientId);
                    PushNotification("Diet Submitted", $"{(p?.Name ?? ("Patient #" + d.PatientId))} • {d.Date}");
                }
                SystemSounds.Asterisk.Play();
            }
            _lastDietEntryIds = dietEntries.Select(d => d.Id).ToHashSet();
        }
        catch { /* fail-soft: avoid UI crash, trade-off = hidden errors */ }
    }

    private void PushNotification(string type, string message)
    {
        _notifications.Add((System.DateTime.Now, type, message));
        if (_notifications.Count > 200) _notifications.RemoveRange(0, _notifications.Count - 200); // ring buffer trim
        _unread++; UpdateTitle();
        if (_view == NurseView.Notifications) BuildNotificationsView();
    }

    private void UpdateTitle()
    {
        var baseTitle = "AyurCare - Nurse";
        Text = _unread > 0 ? baseTitle + " (" + _unread + " new)" : baseTitle;
    }

    private void BuildHeader()
    {
        // Minimal header (brand only) – demonstrates simple TableLayoutPanel usage
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        layout.Controls.Add(_brand, 0, 0);
        _headerRight.Controls.Clear();
        layout.Controls.Add(_headerRight, 1, 0);
        _header.Controls.Clear(); _header.Controls.Add(layout);
    }

    private void BuildSidebar()
    {
        _sidebar.Controls.Clear();
        var patients = IconBtn("Patients", SidebarIcons.Patients);
        var appt = IconBtn("Appointments", SidebarIcons.Appointments);
        var diet = IconBtn("Diet Tools", SidebarIcons.MealTracker);
        var notif = IconBtn("Notifications", SidebarIcons.Bell);
        var logout = IconBtn("Logout", SidebarIcons.Logout);
        foreach (var c in new Control[] { patients, appt, diet, notif }) { c.Dock = DockStyle.Top; _sidebar.Controls.Add(c); _sidebar.Controls.SetChildIndex(c, 0); }
        logout.Dock = DockStyle.Bottom; _sidebar.Controls.Add(logout);

        // Event subscriptions (lambda closures capture 'this')
        patients.Click += (_, __) => ShowView(NurseView.Patients);
        appt.Click += (_, __) => ShowView(NurseView.Appointments);
        diet.Click += (_, __) => ShowView(NurseView.DietTools);
        notif.Click += (_, __) => { _unread = 0; UpdateTitle(); ShowView(NurseView.Notifications); };
        logout.Click += (_, __) => { Close(); Application.OpenForms[0]?.Show(); };
    }

    private void BuildRibbon()
    {
        _ribbon.Controls.Clear();
        if (_view == NurseView.Patients)
        {
            var searchPill = new Panel { Width = 420, Height = 36, Padding = new Padding(12, 6, 12, 6), Margin = new Padding(8, 4, 8, 4) };
            searchPill.BackColor = UiTheme.Colors.Input; searchPill.ForeColor = UiTheme.Colors.Foreground;
            searchPill.Paint += (_, pe) =>
            {
                var g = pe.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var path = Rounded(new Rectangle(0, 0, searchPill.Width - 1, searchPill.Height - 1), 18);
                using var br = new SolidBrush(UiTheme.Colors.Input);
                using var pen = new Pen(UiTheme.Colors.Border);
                g.FillPath(br, path); g.DrawPath(pen, path);
            };
            _txtSearch.BorderStyle = BorderStyle.None; _txtSearch.Dock = DockStyle.Fill; _txtSearch.BackColor = UiTheme.Colors.Input; _txtSearch.ForeColor = UiTheme.Colors.Foreground;
            _txtSearch.TextChanged += (_, __) => { if (_view == NurseView.Patients) LoadPatients(); };
            searchPill.Controls.Add(_txtSearch);
            _ribbon.Controls.Add(searchPill);
            _ribbon.Controls.Add(_btnRecordVitals);
            _btnRecordVitals.Click += (_, __) => OpenVitalsForSelected();
        }
    }

    private static System.Drawing.Drawing2D.GraphicsPath Rounded(Rectangle r, int radius)
    {
        int d = radius * 2; var gp = new System.Drawing.Drawing2D.GraphicsPath();
        gp.StartFigure(); gp.AddArc(r.X, r.Y, d, d, 180, 90); gp.AddArc(r.Right - d, r.Y, d, d, 270, 90); gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90); gp.CloseFigure(); return gp;
    }

    // View router: clears host, rebuilds context UI, reapplies theme for fresh controls
    private void ShowView(NurseView view)
    {
        _view = view; _content.Controls.Clear(); BuildRibbon();
        switch (view)
        {
            case NurseView.Patients:
                _brand.Text = "Nurses"; BuildPatientsView(); break;
            case NurseView.Appointments:
                _brand.Text = "Appointments"; BuildAppointmentsView(); break;
            case NurseView.DietTools:
                _brand.Text = "Diet Tools"; BuildDietToolsView(); break;
            case NurseView.Notifications:
                _brand.Text = "Notifications"; BuildNotificationsView(); break;
        }
        UiTheme.Apply(this);
    }

    private void BuildPatientsView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Padding = new Padding(16) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        var condBox = new GroupBox { Text = "Conditions", Dock = DockStyle.Fill, Tag = "surface" }; condBox.Controls.Add(_lbConditions); root.Controls.Add(condBox, 0, 0);
        var patBox = new GroupBox { Text = "Patients", Dock = DockStyle.Fill, Tag = "surface" };
        _lvPatients.Columns.Clear(); _lvPatients.Columns.Add("Name", 200); _lvPatients.Columns.Add("Age", 60); _lvPatients.Columns.Add("Gender", 80); _lvPatients.Columns.Add("Condition", 180);
        patBox.Controls.Add(_lvPatients); root.Controls.Add(patBox, 1, 0);

        var details = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        details.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        details.RowStyles.Add(new RowStyle(SizeType.Percent, 33));
        details.RowStyles.Add(new RowStyle(SizeType.Percent, 33));
        var apptBox = new GroupBox { Text = "Upcoming Appointments", Dock = DockStyle.Fill, Tag = "surface" };
        _lvAppts.Columns.Clear(); _lvAppts.Columns.Add("When", 160); _lvAppts.Columns.Add("Status", 100); _lvAppts.Columns.Add("Reason", 200); apptBox.Controls.Add(_lvAppts);
        var vitBox = new GroupBox { Text = "Recent Vitals", Dock = DockStyle.Fill, Tag = "surface" };
        _lvVitals.Columns.Clear(); _lvVitals.Columns.Add("When", 160); _lvVitals.Columns.Add("Temp (°C)", 90); _lvVitals.Columns.Add("HR", 80); vitBox.Controls.Add(_lvVitals);
        var rxBox = new GroupBox { Text = "Prescriptions", Dock = DockStyle.Fill, Tag = "surface" };
        _lvRx.Columns.Clear(); _lvRx.Columns.Add("Date", 120); _lvRx.Columns.Add("Drug", 180); _lvRx.Columns.Add("Dose", 120); rxBox.Controls.Add(_lvRx);
        details.Controls.Add(apptBox, 0, 0); details.Controls.Add(vitBox, 0, 1); details.Controls.Add(rxBox, 0, 2); root.Controls.Add(details, 2, 0);

        var historyBox = new GroupBox { Text = "Medical History", Dock = DockStyle.Fill, Tag = "surface" }; historyBox.Controls.Add(_history); root.Controls.Add(historyBox, 3, 0);
        _content.Controls.Add(root);

        // Rebind events idempotently (remove then add)
        _lvPatients.SelectedIndexChanged -= OnPatientSelected; _lvPatients.SelectedIndexChanged += OnPatientSelected;
        _txtSearch.TextChanged += (_, __) => LoadPatients();
        _lbConditions.SelectedIndexChanged += (_, __) => LoadPatients();
        LoadPatients();
    }

    private void BuildAppointmentsView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Padding = new Padding(16) };
        var apptBox = new GroupBox { Text = "Appointments", Dock = DockStyle.Fill, Tag = "surface" };
        _lvAppts.Columns.Clear(); _lvAppts.Columns.Add("When", 220); _lvAppts.Columns.Add("Patient", 220); _lvAppts.Columns.Add("Status", 120); apptBox.Controls.Add(_lvAppts);
        root.Controls.Add(apptBox, 0, 0); _content.Controls.Add(root); LoadAppointmentsList();
    }

    private void BuildDietToolsView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        bar.Controls.Add(new Label { Text = "Patient:", AutoSize = true, Margin = new Padding(0, 8, 8, 8) });
        _cmbDietPatient.DisplayMember = nameof(Patient.Name); _cmbDietPatient.ValueMember = nameof(Patient.Id);
        _cmbDietPatient.DataSource = _patients.Patients.OrderBy(p => p.Name).ToList();
        bar.Controls.Add(_cmbDietPatient);
        bar.Controls.Add(new Label { Text = "Date:", AutoSize = true, Margin = new Padding(16, 8, 8, 8) });
        _dietDate.Value = DateTime.Today; bar.Controls.Add(_dietDate);
        root.Controls.Add(bar, 0, 0);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        actions.Controls.Add(_btnOpenDietMonitor); actions.Controls.Add(_btnOpenDietIntake); root.Controls.Add(actions, 0, 1);
        var info = new Label { Text = "Use Diet Monitor to compare plan vs intake, or Log Diet Intake to record meals.", AutoSize = true, Margin = new Padding(0, 12, 0, 0), ForeColor = UiTheme.Colors.Muted };
        root.Controls.Add(info, 0, 2);
        _content.Controls.Add(root);

        _btnOpenDietMonitor.Click += (_, __) => { using var f = new Nurse.DietMonitorForm(); f.ShowDialog(this); };
        _btnOpenDietIntake.Click += (_, __) => { int? pid = _cmbDietPatient.SelectedItem is Patient p ? p.Id : null; using var f = new Nurse.DietIntakeForm(pid); f.ShowDialog(this); };
    }

    private void BuildNotificationsView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Padding = new Padding(16) };
        var box = new GroupBox { Text = "Recent Notifications", Dock = DockStyle.Fill, Tag = "surface" };
        _lvNotifications.Columns.Clear(); _lvNotifications.Columns.Add("When", 160); _lvNotifications.Columns.Add("Type", 140); _lvNotifications.Columns.Add("Message", 480);
        box.Controls.Add(_lvNotifications); root.Controls.Add(box, 0, 0); _content.Controls.Add(root); LoadNotifications();
    }

    private void LoadNotifications()
    {
        _lvNotifications.BeginUpdate(); _lvNotifications.Items.Clear();
        foreach (var n in _notifications.OrderByDescending(n => n.When).Take(300))
            _lvNotifications.Items.Add(new ListViewItem(new[] { n.When.ToString("g"), n.Type, n.Message }));
        _lvNotifications.EndUpdate();
    }

    private void OnPatientSelected(object? sender, System.EventArgs e)
    {
        LoadDetails(); if (_lvPatients.SelectedItems.Count > 0 && _lvPatients.SelectedItems[0].Tag is Patient p) _history.LoadFor(p.Id);
    }

    private void LoadConditions()
    {
        _lbConditions.Items.Clear(); _lbConditions.Items.Add("All");
        foreach (var cond in _patients.Patients.Select(p => p.Condition).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c => c)) _lbConditions.Items.Add(cond);
        _lbConditions.SelectedIndex = 0;
    }

    private void LoadPatients()
    {
        _lvPatients.Items.Clear(); var q = _patients.Patients.AsQueryable();
        var sel = _lbConditions.SelectedItem?.ToString(); if (!string.IsNullOrWhiteSpace(sel) && sel != "All") q = q.Where(p => p.Condition == sel);
        var filter = _txtSearch.Text?.Trim(); if (!string.IsNullOrWhiteSpace(filter)) q = q.Where(p => p.Name.Contains(filter) || p.Condition.Contains(filter));
        foreach (var p in q.OrderBy(p => p.Name).ToList()) _lvPatients.Items.Add(new ListViewItem(new[] { p.Name, p.Age.ToString(), p.Gender, p.Condition }) { Tag = p });
        if (_lvPatients.Items.Count > 0) _lvPatients.Items[0].Selected = true; else { _lvAppts.Items.Clear(); _lvVitals.Items.Clear(); _lvRx.Items.Clear(); }
        if (_view == NurseView.Patients) LoadDetails();
    }

    private void LoadDetails()
    {
        if (_lvPatients.SelectedItems.Count == 0 || _lvPatients.SelectedItems[0].Tag is not Patient p) { _lvAppts.Items.Clear(); _lvVitals.Items.Clear(); _lvRx.Items.Clear(); return; }
        _lvAppts.Items.Clear(); foreach (var a in _patients.Appointments.Where(a => a.PatientId == p.Id).OrderBy(a => a.StartsAt).Take(8).ToList()) _lvAppts.Items.Add(new ListViewItem(new[] { a.StartsAt.ToString(), a.Status.ToString(), a.Reason ?? "-" }));
        _lvVitals.Items.Clear(); foreach (var v in _patients.VitalRecords.Where(v => v.PatientId == p.Id).OrderByDescending(v => v.RecordedAt).Take(8).ToList()) _lvVitals.Items.Add(new ListViewItem(new[] { v.RecordedAt.ToString(), v.TemperatureC.ToString("F1"), v.HeartRate.ToString() }));
        _lvRx.Items.Clear(); foreach (var pr in _patients.Prescriptions.Where(r => r.PatientId == p.Id).OrderByDescending(r => r.Date).Take(8).ToList()) { var date = pr.Date.ToDateTime(TimeOnly.MinValue).ToString(); _lvRx.Items.Add(new ListViewItem(new[] { date, pr.DrugName, pr.Dosage ?? string.Empty })); }
    }

    private void LoadAppointmentsList()
    {
        _lvAppts.Items.Clear(); foreach (var a in _patients.Appointments.OrderBy(a => a.StartsAt).Take(200).ToList()) { var p = _patients.Patients.FirstOrDefault(x => x.Id == a.PatientId); _lvAppts.Items.Add(new ListViewItem(new[] { a.StartsAt.ToString(), p?.Name ?? ($"Patient #{a.PatientId}"), a.Status.ToString() }) { Tag = a }); }
    }

    private void OpenVitalsForSelected()
    {
        if (_view != NurseView.Patients) { MessageBox.Show(this, "Switch to Patients view and select a patient.", "Vitals", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (_lvPatients.SelectedItems.Count == 0 || _lvPatients.SelectedItems[0].Tag is not Patient p) { MessageBox.Show(this, "Select a patient", "Vitals", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using var f = new VitalEntryForm(new PatientsContext(), p); f.ShowDialog(this); LoadDetails();
    }
}
