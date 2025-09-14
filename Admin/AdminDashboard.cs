// Topic Tags: UI/UX+Accessibility; Metrics+Packaging
// Role: Admin main dashboard shell – presents stats, navigation surfaces; exercises theming & layout consistency.
// WALKTHROUGH SUMMARY:
// - Inheritance: AdminDashboard : Form (custom window)
// - Composition: Multiple DbContext fields + UI controls retained as private state
// - Enums: ViewKind for controlled navigation state machine
// - LINQ: Aggregations, grouping, ordering for KPIs and status reports
// - Events: Click handlers (lambdas), SelectedIndexChanged, custom KeyDown logic (F5 refresh)
// - Patterns: Lazy view building (ShowX methods), small helper factory methods (SmartKpi), region directives to group concerns
// - Theming: UiTheme.Apply after dynamic control tree changes
// - Resource management: using pattern for short-lived dialogs

using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;
using System.Linq;
using System.Collections.Generic;

namespace Win_Forms_App;

public class AdminDashboard : Form
{
    // DbContexts (EF Core) – aggregated directly (no DI container). Each encapsulates a database logical domain.
    private readonly EmployeesContext _employees = new();
    private readonly PatientsContext _patients = new();
    private readonly FoodsContext _foods = new();
    private readonly DietPlansContext _plans = new(); // legacy diet context still in use for admin aggregation

    // Enum provides a closed set of navigation states – clearer than magic strings
    private enum ViewKind { Dashboard, Patients, StatusReport, Appointments, Settings, Employees }
    private ViewKind _currentView = ViewKind.Dashboard;

    // Header + branding controls
    private readonly Panel _header = new() { Dock = DockStyle.Top, Height = 56 };
    private readonly AnimatedHeaderLabel _brand = new() { Text = "AyurCare" };
    private readonly ToolTip _tt = new();

    // Footer / status strip (shows environment + meta info)
    private readonly StatusStrip _status = new() { SizingGrip = false, Dock = DockStyle.Bottom, ShowItemToolTips = true };
    private readonly ToolStripDropDownButton _helpDrop = new("Help") { DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly ToolStripStatusLabel _lblServer = new("Server: OK");
    private readonly ToolStripStatusLabel _lblCenterSpacer = new() { Spring = true }; // Spacer using Spring for layout stretching
    private readonly ToolStripStatusLabel _lblSync = new("Sync: Idle") { TextAlign = ContentAlignment.MiddleCenter };
    private readonly ToolStripStatusLabel _lblRightSpacer = new() { Spring = true };
    private readonly ToolStripStatusLabel _lblVersion = new($"v{Application.ProductVersion}");

    // Primary layout panels
    private readonly Panel _sidebar = new() { Dock = DockStyle.Left, Width = 220 }; // replaced later by FloatingSidebar wrapper
    private readonly Panel _content = new() { Dock = DockStyle.Fill };
    private readonly FlowLayoutPanel _ribbon = new() { Dock = DockStyle.Top, Height = 48, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Tag = "surface" };

    // Dashboard KPI labels (base counts cached for potential animations)
    private readonly Label _lblUsers = new();
    private readonly Label _lblPlans = new();
    private readonly Label _lblVisits = new();
    private readonly Label _lblSales = new();
    private int _baseUsers; private int _basePlans; private int _baseVisits; private decimal _baseSales; // base values for display/override

    // Patients view controls
    private readonly ListView _lvUsers = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
    private readonly TextBox _txtPatientSearch = new() { Width = 220, PlaceholderText = "Search patients..." };
    private readonly ListView _lvPatientSnapshot = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private Shared.MedicalHistoryPanel _patientHistory = new();
    private ContextMenuStrip _snapshotMenu = new();

    // Status report view controls
    private readonly ListView _lvStatus = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private readonly ComboBox _patientFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };

    // Appointments view
    private readonly ListView _lvAppointments = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };

    // Settings view controls
    private readonly ComboBox _cmbTheme = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly ComboBox _cmbLanguage = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly CheckBox _chkRememberLogin = new() { Text = "Remember login by default" };

    public AdminDashboard()
    {
        Text = "AyurCare - Admin Dashboard";
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Nirmala UI", 11f);
        MinimumSize = new Size(1120, 720);
        WindowState = FormWindowState.Maximized;

        BuildHeader();
        BuildFooter();

        // Add initial layout (ordering matters: fill gets added first or last depending on dock stacking)
        Controls.Add(_content); Controls.Add(_ribbon); Controls.Add(_sidebar); Controls.Add(_header); Controls.Add(_status);

        // Load event: initial population + theming (UiTheme.Apply will style newly added controls)
        Load += (_, __) => { LoadPatients(); ShowDashboard(); UiTheme.Apply(this); _brand.Start(); };

        // Wrap static sidebar with floating panel for nicer edge spacing & scroll handling
        Controls.Remove(_sidebar);
        var host = new Panel { Dock = DockStyle.Left, Width = _sidebar.Width + 12, BackColor = UiTheme.Colors.Background, Padding = new Padding(8, 12, 4, 12) };
        var floating = new FloatingSidebar { Dock = DockStyle.Fill };
        host.Controls.Add(floating);
        Controls.Add(host);
        ReplaceSidebarWithIcons();
    }

    #region Header/Footer
    private void BuildHeader()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _brand.Font = new Font("Segoe UI Variable Display", 16f, FontStyle.Bold); // override size
        layout.Controls.Add(_brand, 0, 0);
        _header.Controls.Add(layout);
    }

    private void BuildFooter()
    {
        // Build help dropdown (demonstrates menu composition + clipboard operations inside try/catch)
        var miSupport = new ToolStripMenuItem("Open Help..."); miSupport.Click += (_, __) => { using var d = new UI.HelpDialog(); d.ShowDialog(this); };
        var miAbout = new ToolStripMenuItem("About..."); miAbout.Click += (_, __) => { using var d = new UI.AboutDialog(); d.ShowDialog(this); };
        var miEmail = new ToolStripMenuItem("Email: admin@ayurcare.local"); miEmail.Click += (_, __) => { try { Clipboard.SetText("admin@ayurcare.local"); } catch { } };
        var miPhone = new ToolStripMenuItem("Phone: +94 71 234 5678"); miPhone.Click += (_, __) => { try { Clipboard.SetText("+94712345678"); } catch { } };
        var miCopyEmail = new ToolStripMenuItem("Copy email"); miCopyEmail.Click += (_, __) => { try { Clipboard.SetText("admin@ayurcare.local"); } catch { } };
        var miCopyPhone = new ToolStripMenuItem("Copy phone"); miCopyPhone.Click += (_, __) => { try { Clipboard.SetText("+94712345678"); } catch { } };
        _helpDrop.DropDownItems.AddRange(new ToolStripItem[] { miSupport, miAbout, new ToolStripSeparator(), miEmail, miPhone, new ToolStripSeparator(), miCopyEmail, miCopyPhone });
        _status.Items.AddRange(new ToolStripItem[] { _helpDrop, new ToolStripSeparator(), _lblServer, _lblCenterSpacer, _lblSync, _lblRightSpacer, _lblVersion });
        StyleStatusStrip();

        // Global keyboard shortcuts: F5 refresh, Ctrl+L logout
        KeyPreview = true; // allows form-level interception
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.F5) { RefreshDashboardIfVisible(); e.Handled = true; }
            if (e.Control && e.KeyCode == Keys.L) { Logout(); e.Handled = true; }
        };
    }

    private void StyleStatusStrip()
    {
        _status.BackColor = UiTheme.Colors.Surface;
        foreach (ToolStripItem it in _status.Items) it.ForeColor = UiTheme.Colors.Foreground;
    }
    #endregion

    #region Dashboard
    private void ShowDashboard()
    {
        _currentView = ViewKind.Dashboard; _content.Controls.Clear();

        // Root grid: 4 columns (equal) x 3 rows (KPIs + 4 modules)
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3, Padding = new Padding(16) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        var title = new Label { Text = "Dashboard", AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
        root.Controls.Add(title, 0, 0); root.SetColumnSpan(title, 4);

        RecomputeBaseStats(); // gather fresh metrics

        // KPI strip (FlowLayout for natural wrapping if window shrinks)
        var kpiStrip = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        kpiStrip.Controls.Add(SmartKpi("Patients", _baseUsers.ToString("N0"), FluentIconKind.Users));
        kpiStrip.Controls.Add(SmartKpi("Meal Plans", _basePlans.ToString("N0"), FluentIconKind.Diet));
        kpiStrip.Controls.Add(SmartKpi("Appts Today", _baseVisits.ToString("N0"), FluentIconKind.Calendar));
        kpiStrip.Controls.Add(SmartKpi("Pending Reviews", PendingReviewsCount().ToString(), FluentIconKind.Alert));
        root.Controls.Add(kpiStrip, 0, 1); root.SetColumnSpan(kpiStrip, 4);

        // 4 bottom modules (feed, quick actions, health, risk)
        var activity = BuildActivityFeed(); root.Controls.Add(activity, 0, 2);
        var quick = BuildQuickActions(); root.Controls.Add(quick, 1, 2);
        var health = BuildSystemHealthAndEngagement(); root.Controls.Add(health, 2, 2);
        var risk = BuildRiskAndHeatmap(); root.Controls.Add(risk, 3, 2);

        _content.Controls.Add(root);
        UiTheme.Apply(this); // restyle newly added children
        BuildAdminRibbon("Dashboard");
    }

    private int PendingReviewsCount()
    {
        // DIET DB cross-check: catch exceptions to avoid blocking admin UI
        try
        {
            using var diet = new DietContext();
            return diet.DietEntries.Count(d => d.SubmittedToDoctor);
        }
        catch { return 0; }
    }

    // Small internal enum for KPI icon dispatch
    private enum FluentIconKind { Users, Diet, Calendar, Alert }

    // Factory for a KPI card: demonstrates drawing via Paint event and closure usage
    private Control SmartKpi(string label, string value, FluentIconKind icon)
    {
        var panel = new Panel { Width = 250, Height = 120, Margin = new Padding(12, 8, 12, 8), Padding = new Padding(16, 14, 16, 14), Tag = "surface" };
        panel.Paint += (_, e) =>
        {
            var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(UiTheme.Colors.Border);
            g.Clear(UiTheme.Colors.Surface);
            g.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            using var accent = new SolidBrush(UiTheme.Colors.Accent); g.FillRectangle(accent, 0, 0, 6, panel.Height);
        };
        var name = new Label { Text = label, AutoSize = true, ForeColor = UiTheme.Colors.Muted, Font = new Font(Font.FontFamily, 11, FontStyle.Regular) };
        var val = new Label { Text = value, AutoSize = true, Font = new Font(Font.FontFamily, 28, FontStyle.Bold) };
        var iconBox = new Panel { Width = 40, Height = 40, BackColor = UiTheme.Colors.Accent, Margin = new Padding(0, 0, 10, 0) };
        iconBox.Paint += (_, e) => DrawIcon(e.Graphics, icon, new Rectangle(8, 8, 24, 24), Color.White);
        var header = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        header.Controls.Add(iconBox); header.Controls.Add(name);
        var stack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize)); stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        stack.Controls.Add(header, 0, 0); stack.Controls.Add(val, 0, 1);
        panel.Controls.Add(stack);
        return panel;
    }

    private void DrawIcon(Graphics g, FluentIconKind kind, Rectangle rect, Color color)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var pen = new Pen(color, 2f) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round, StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
        if (kind == FluentIconKind.Users)
        { g.DrawEllipse(pen, rect.X + 6, rect.Y + 4, 12, 12); g.DrawArc(pen, rect.X + 4, rect.Y + 14, 20, 16, 200, 140); }
        else if (kind == FluentIconKind.Diet)
        { g.DrawEllipse(pen, rect.X + 6, rect.Y + 6, 20, 20); g.DrawLine(pen, rect.X + 16, rect.Y + 6, rect.X + 16, rect.Y + 26); }
        else if (kind == FluentIconKind.Calendar)
        { g.DrawRectangle(pen, rect.X + 4, rect.Y + 8, 24, 18); g.DrawLine(pen, rect.X + 4, rect.Y + 14, rect.X + 28, rect.Y + 14); g.DrawLine(pen, rect.X + 10, rect.Y + 8, rect.X + 10, rect.Y + 4); g.DrawLine(pen, rect.X + 22, rect.Y + 8, rect.X + 22, rect.Y + 4); }
        else if (kind == FluentIconKind.Alert)
        { var pts = new[] { new Point(rect.X + 16, rect.Y + 4), new Point(rect.X + 28, rect.Y + 28), new Point(rect.X + 4, rect.Y + 28) }; g.DrawPolygon(pen, pts); g.DrawLine(pen, rect.X + 16, rect.Y + 12, rect.X + 16, rect.Y + 20); g.DrawEllipse(pen, rect.X + 15, rect.Y + 22, 2, 2); }
    }

    private Control BuildActivityFeed()
    {
        var box = new GroupBox { Text = "Activity Feed", Dock = DockStyle.Fill, Tag = "surface" };
        var lv = new ListView { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
        lv.Columns.Add("Time", 90); lv.Columns.Add("Event", 140); lv.Columns.Add("Info", 300); lv.Columns.Add("Tag", 70);

        var recent = new List<(DateTime When, string Event, string Info, string Tag)>();
        // Aggregate latest patients, appointments, plans (demo feed)
        foreach (var p in _patients.Patients.OrderByDescending(p => p.Id).Take(15)) recent.Add((DateTime.Now.AddMinutes(-5), "Patient", p.Name, "New"));
        foreach (var a in _patients.Appointments.OrderByDescending(a => a.StartsAt).Take(15))
        {
            var p = _patients.Patients.FirstOrDefault(x => x.Id == a.PatientId);
            recent.Add((a.StartsAt, "Appointment", (p?.Name ?? ("Patient #" + a.PatientId)) + " " + a.Status, a.Status.ToString()));
        }
        foreach (var m in _plans.MealPlans.OrderByDescending(m => m.Date).Take(15))
        {
            var p = _patients.Patients.FirstOrDefault(x => x.Id == m.PatientId);
            recent.Add((m.Date.ToDateTime(TimeOnly.MinValue), "Meal Plan", p?.Name ?? ("Patient #" + m.PatientId), m.Status.ToString()));
        }

        foreach (var r in recent.OrderByDescending(r => r.When).Take(60))
        {
            var lvi = new ListViewItem(new[] { r.When.ToString("HH:mm"), r.Event, r.Info, r.Tag });
            if (r.Tag.Contains("Rejected")) lvi.ForeColor = Color.OrangeRed;
            else if (r.Tag.Contains("Submitted")) lvi.ForeColor = Color.Orange;
            else if (r.Tag.Contains("Approved") || r.Tag.Contains("Confirmed")) lvi.ForeColor = Color.LightGreen;
            lv.Items.Add(lvi);
        }
        box.Controls.Add(lv);
        return box;
    }

    private Control BuildQuickActions()
    {
        var box = new GroupBox { Text = "Quick Actions", Dock = DockStyle.Fill, Tag = "surface" };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12), FlowDirection = FlowDirection.LeftToRight, WrapContents = true };

        Button Action(string text, System.Action onClick, FluentIconKind icon)
        {
            var b = new Button { Text = "  " + text, Width = 200, Height = 50, FlatStyle = FlatStyle.Flat };
            b.FlatAppearance.BorderSize = 1; b.FlatAppearance.BorderColor = UiTheme.Colors.Border;
            b.BackColor = UiTheme.Colors.Surface; b.ForeColor = UiTheme.Colors.Foreground; b.Font = new Font(Font.FontFamily, 11, FontStyle.Bold);
            b.Paint += (_, e) => DrawIcon(e.Graphics, icon, new Rectangle(4, 4, 32, 32), UiTheme.Colors.Accent);
            b.Click += (_, __) => onClick();
            b.MouseEnter += (_, __) => b.BackColor = UiTheme.Colors.ButtonHover;
            b.MouseLeave += (_, __) => b.BackColor = UiTheme.Colors.Surface;
            return b;
        }
        flow.Controls.Add(Action("Add Patient", () => AddUser(this, System.EventArgs.Empty), FluentIconKind.Users));
        flow.Controls.Add(Action("View Appts", () => ShowAppointments(), FluentIconKind.Calendar));
        flow.Controls.Add(Action("Refresh", () => ShowDashboard(), FluentIconKind.Alert));
        box.Controls.Add(flow);
        return box;
    }

    private Control BuildSystemHealthAndEngagement()
    {
        var box = new GroupBox { Text = "System & Engagement", Dock = DockStyle.Fill, Tag = "surface" };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        // System health metrics – simplistic representation
        var sys = new ListView { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
        sys.Columns.Add("Metric", 140); sys.Columns.Add("Value", 100); sys.Columns.Add("Status", 100);
        sys.Items.Add(new ListViewItem(new[] { "DB Patients", _patients.Patients.Count().ToString(), "OK" }));
        sys.Items.Add(new ListViewItem(new[] { "DB Plans", _plans.MealPlans.Count().ToString(), "OK" }));
        sys.Items.Add(new ListViewItem(new[] { "Latency", "~" + new System.Random().Next(40, 120) + "ms", "Nominal" }));
        sys.Items.Add(new ListViewItem(new[] { "Errors(24h)", "0", "Clear" }));
        layout.Controls.Add(sys, 0, 0);

        // Engagement distribution (MealPlan.Status grouping)
        var engage = new ListView { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
        engage.Columns.Add("Status", 140); engage.Columns.Add("Count", 80);
        var statusGroups = _plans.MealPlans.GroupBy(m => m.Status).Select(g => new { g.Key, Count = g.Count() }).ToList();
        foreach (var g in statusGroups) engage.Items.Add(new ListViewItem(new[] { g.Key.ToString(), g.Count.ToString() }));
        layout.Controls.Add(engage, 0, 1);

        box.Controls.Add(layout);
        return box;
    }

    private Control BuildRiskAndHeatmap()
    {
        var box = new GroupBox { Text = "Risk Alerts", Dock = DockStyle.Fill, Tag = "surface" };
        var risk = new ListView { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
        risk.Columns.Add("Patient", 180); risk.Columns.Add("Alert", 320);
        foreach (var alert in ComputeRiskAlerts().Take(12))
        {
            var lvi = new ListViewItem(new[] { alert.Patient, alert.Alert });
            lvi.ForeColor = alert.Severity switch { 2 => Color.OrangeRed, 1 => Color.Orange, _ => UiTheme.Colors.Foreground };
            risk.Items.Add(lvi);
        }
        box.Controls.Add(risk);
        return box;
    }

    private IEnumerable<(string Patient, string Alert, int Severity)> ComputeRiskAlerts()
    {
        // Example of yield return (iterator) pattern
        foreach (var v in _patients.VitalRecords.OrderByDescending(v => v.RecordedAt).Take(400))
        {
            var patient = _patients.Patients.FirstOrDefault(p => p.Id == v.PatientId); if (patient == null) continue;
            if (v.TemperatureC >= 38.5) yield return (patient.Name, $"High fever {v.TemperatureC:F1}°C", 2);
            else if (v.Systolic >= 150 || v.Diastolic >= 95) yield return (patient.Name, $"Elevated BP {v.Systolic}/{v.Diastolic}", 1);
        }
        var cutoff = System.DateTime.Today.AddDays(-90);
        foreach (var p in _patients.Patients)
        {
            bool recentAppt = _patients.Appointments.Any(a => a.PatientId == p.Id && a.StartsAt >= cutoff);
            if (!recentAppt) yield return (p.Name, "No follow-up in 90d", 1);
        }
    }
    #endregion

    #region Patients View
    private void ShowUsers()
    {
        _currentView = ViewKind.Patients; _content.Controls.Clear();
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(12) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true }; bar.Controls.Add(new Label { Text = "Search:", AutoSize = true, Margin = new Padding(0, 12, 8, 8) }); bar.Controls.Add(_txtPatientSearch); root.Controls.Add(bar, 0, 0); root.Controls.Add(new Panel(), 1, 0);
        var left = new GroupBox { Text = "Patients", Dock = DockStyle.Fill, Tag = "surface" };
        _lvUsers.Columns.Clear(); _lvUsers.Columns.Add("ID", 60); _lvUsers.Columns.Add("Name", 220); _lvUsers.Columns.Add("Age", 80); _lvUsers.Columns.Add("Gender", 100); _lvUsers.Columns.Add("Condition", 260);
        left.Controls.Add(_lvUsers); root.Controls.Add(left, 0, 1);
        var tabs = new TabControl { Dock = DockStyle.Fill }; var tabHistory = new TabPage("Medical History"); var tabSnapshot = new TabPage("Snapshot");
        tabHistory.Controls.Add(_patientHistory); _lvPatientSnapshot.Columns.Clear(); _lvPatientSnapshot.Columns.Add("Type", 140); _lvPatientSnapshot.Columns.Add("Info", 420);
        BuildSnapshotContextMenu(); _lvPatientSnapshot.ContextMenuStrip = _snapshotMenu; _lvPatientSnapshot.ItemActivate += (_, __) => OnSnapshotActivate(); tabSnapshot.Controls.Add(_lvPatientSnapshot);
        tabs.TabPages.Add(tabHistory); tabs.TabPages.Add(tabSnapshot); root.Controls.Add(tabs, 1, 1);
        _content.Controls.Add(root); UiTheme.Apply(this);
        _txtPatientSearch.TextChanged -= FilterPatients; _txtPatientSearch.TextChanged += FilterPatients; _lvUsers.SelectedIndexChanged -= OnAdminPatientSelected; _lvUsers.SelectedIndexChanged += OnAdminPatientSelected;
        LoadUsersIntoList(_txtPatientSearch.Text); BuildAdminRibbon("Patients");
    }
    private void FilterPatients(object? s, System.EventArgs e) => LoadUsersIntoList(_txtPatientSearch.Text);
    private void LoadUsersIntoList(string? filter = null)
    { _lvUsers.Items.Clear(); var q = _patients.Patients.AsQueryable(); if (!string.IsNullOrWhiteSpace(filter)) { var f = filter.Trim(); q = q.Where(p => p.Name.Contains(f) || p.Gender.Contains(f) || p.Condition.Contains(f)); } foreach (var p in q.OrderBy(p => p.Name)) _lvUsers.Items.Add(new ListViewItem(new[] { p.Id.ToString(), p.Name, p.Age.ToString(), p.Gender, p.Condition }) { Tag = p }); }
    private void OnAdminPatientSelected(object? s, System.EventArgs e)
    { if (_lvUsers.SelectedItems.Count == 0 || _lvUsers.SelectedItems[0].Tag is not Patient p) { _lvPatientSnapshot.Items.Clear(); return; } _patientHistory.LoadFor(p.Id); LoadPatientSnapshot(p); }
    private void BuildSnapshotContextMenu() { _snapshotMenu = new ContextMenuStrip(); }
    private void LoadPatientSnapshot(Patient p)
    { _lvPatientSnapshot.Items.Clear(); var pr = _patients.Prescriptions.Where(r => r.PatientId == p.Id).OrderByDescending(r => r.Date).FirstOrDefault(); if (pr != null) _lvPatientSnapshot.Items.Add(new ListViewItem(new[] { "Prescription", pr.DrugName + (string.IsNullOrWhiteSpace(pr.Dosage) ? string.Empty : (" • " + pr.Dosage)) })); var v = _patients.VitalRecords.Where(v => v.PatientId == p.Id).OrderByDescending(v => v.RecordedAt).FirstOrDefault(); if (v != null) _lvPatientSnapshot.Items.Add(new ListViewItem(new[] { "Vitals", $"{v.RecordedAt:g} • {v.TemperatureC:F1}°C • HR {v.HeartRate}" })); var a = _patients.Appointments.Where(a => a.PatientId == p.Id && a.StartsAt >= System.DateTime.Today).OrderBy(a => a.StartsAt).FirstOrDefault(); if (a != null) _lvPatientSnapshot.Items.Add(new ListViewItem(new[] { "Appointment", a.StartsAt.ToString() + (string.IsNullOrWhiteSpace(a.Reason) ? string.Empty : ($" • {a.Reason}")) })); var pending = _plans.DietEntries.Where(d => d.PatientId == p.Id && d.SubmittedToDoctor).OrderByDescending(d => d.Date).FirstOrDefault(); if (pending != null) _lvPatientSnapshot.Items.Add(new ListViewItem(new[] { "Diet", $"Nurse submitted intake for review ({pending.Date})" })); }
    private Patient? GetSelectedPatient() => _lvUsers.SelectedItems.Count == 0 ? null : _lvUsers.SelectedItems[0].Tag as Patient;
    private void OnSnapshotActivate() { }
    #endregion

    #region Status Report
    private void ShowStatusReport()
    {
        _currentView = ViewKind.StatusReport; _content.Controls.Clear();
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(12) }; panel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true }; bar.Controls.Add(new Label { Text = "Patient:", AutoSize = true, Margin = new Padding(0, 8, 8, 8) });
        _patientFilter.DisplayMember = nameof(Patient.Name); _patientFilter.ValueMember = nameof(Patient.Id); _patientFilter.DataSource = _patients.Patients.OrderBy(p => p.Name).ToList(); _patientFilter.SelectedIndexChanged += (_, __) => LoadStatusRows(); bar.Controls.Add(_patientFilter); panel.Controls.Add(bar, 0, 0);
        _lvStatus.Columns.Clear(); _lvStatus.Columns.Add("Status", 160); _lvStatus.Columns.Add("Count", 100); _lvStatus.Columns.Add("Most Recent", 220); _lvStatus.Columns.Add("Notes", 380); panel.Controls.Add(_lvStatus, 0, 1);
        _content.Controls.Add(panel); LoadStatusRows(); UiTheme.Apply(this); BuildAdminRibbon("StatusReport");
    }
    private void LoadStatusRows()
    { _lvStatus.Items.Clear(); int? pid = _patientFilter.SelectedItem is Patient pSel ? pSel.Id : null; var q = _plans.MealPlans.AsQueryable(); if (pid.HasValue) q = q.Where(x => x.PatientId == pid.Value); var groups = q.GroupBy(m => m.Status).Select(g => new { Status = g.Key, Count = g.Count(), Latest = g.OrderByDescending(m => m.Date).FirstOrDefault() }).ToList(); foreach (var s in groups.OrderBy(g => g.Status)) { string statusText = s.Status switch { MealPlanStatus.Draft => "Draft", MealPlanStatus.Submitted => "Submitted (Awaiting Doctor)", MealPlanStatus.Approved => "Approved", MealPlanStatus.Rejected => "Rejected", MealPlanStatus.Archived => "Archived", _ => s.Status.ToString() }; var recent = s.Latest?.Date.ToString() ?? "-"; var note = s.Latest?.RejectionReason ?? string.Empty; _lvStatus.Items.Add(new ListViewItem(new[] { statusText, s.Count.ToString(), recent, note })); } }
    #endregion

    #region Appointments
    private void ShowAppointments()
    {
        _currentView = ViewKind.Appointments; _content.Controls.Clear();
        var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(12) }; main.RowStyles.Add(new RowStyle(SizeType.AutoSize)); main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true }; main.Controls.Add(bar, 0, 0);
        _lvAppointments.Columns.Clear(); _lvAppointments.Columns.Add("Patient", 220); _lvAppointments.Columns.Add("Starts", 200); _lvAppointments.Columns.Add("Status", 120); main.Controls.Add(_lvAppointments, 0, 1);
        _content.Controls.Add(main); UiTheme.Apply(this); LoadAppointments(); BuildAdminRibbon("Appointments");
    }
    private void LoadAppointments()
    { _lvAppointments.Items.Clear(); foreach (var a in _patients.Appointments.OrderBy(a => a.StartsAt).Take(200)) { var p = _patients.Patients.FirstOrDefault(x => x.Id == a.PatientId); _lvAppointments.Items.Add(new ListViewItem(new[] { p?.Name ?? $"Patient #{a.PatientId}", a.StartsAt.ToString(), a.Status.ToString() }) { Tag = a }); } if (_lvAppointments.ContextMenuStrip == null) _lvAppointments.ContextMenuStrip = new ContextMenuStrip(); _lvAppointments.ContextMenuStrip.Items.Clear(); var mi = new ToolStripMenuItem("Send reminder (stub)"); mi.Click += (_, __) => { if (_lvAppointments.SelectedItems.Count == 0) return; var appt = (Appointment)_lvAppointments.SelectedItems[0].Tag; Services.ReminderService.SendAppointmentReminder(appt, null, null); MessageBox.Show(this, "Reminder stub dispatched.", "Appointments", MessageBoxButtons.OK, MessageBoxIcon.Information); }; _lvAppointments.ContextMenuStrip.Items.Add(mi); }
    private void BookAppt(object? s, System.EventArgs e) { using var f = new PatientAppointmentForm(); var r = f.ShowDialog(this); LoadAppointments(); if (r == DialogResult.OK) RefreshDashboardIfVisible(); }
    #endregion

    #region Settings & Employees
    private void ShowSettings()
    {
        _currentView = ViewKind.Settings; _content.Controls.Clear();
        var panel = new TableLayoutPanel { Dock = DockStyle.Top, Padding = new Padding(16), ColumnCount = 2, AutoSize = true }; panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.Controls.Add(new Label { Text = "Theme", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 0); _cmbTheme.Items.Clear(); _cmbTheme.Items.AddRange(new object[] { "Dark", "Light" }); _cmbTheme.SelectedItem = UiTheme.CurrentTheme; panel.Controls.Add(_cmbTheme, 1, 0);
        panel.Controls.Add(new Label { Text = "Language", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 1); _cmbLanguage.Items.Clear(); _cmbLanguage.Items.AddRange(new object[] { "English", "?????", "?????" }); _cmbLanguage.SelectedItem = SettingsStore.Language; panel.Controls.Add(_cmbLanguage, 1, 1);
        panel.Controls.Add(new Label { Text = "Login", AutoSize = true, Margin = new Padding(0, 8, 8, 8) }, 0, 2); panel.Controls.Add(_chkRememberLogin, 1, 2);
        var btnApply = new Button { Text = "Apply", Width = 120 }; var btnClear = new Button { Text = "Clear Dashboard Overrides", Width = 220 };
        btnApply.Click += (_, __) => { UiTheme.SetTheme(_cmbTheme.SelectedItem?.ToString() ?? UiTheme.CurrentTheme); SettingsStore.Language = _cmbLanguage.SelectedItem?.ToString() ?? SettingsStore.Language; UiTheme.Apply(this); MessageBox.Show(this, "Settings applied", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information); };
        btnClear.Click += (_, __) => { SettingsStore.ClearAdminOverrides(); RefreshStatLabels(); MessageBox.Show(this, "Overrides cleared", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information); };
        panel.Controls.Add(btnClear, 0, 3); panel.SetColumnSpan(btnClear, 2); panel.Controls.Add(new Panel(), 0, 4); panel.Controls.Add(btnApply, 1, 4);
        var host = new Panel { Dock = DockStyle.Fill, AutoScroll = true }; host.Controls.Add(panel); _content.Controls.Add(host); UiTheme.Apply(this); BuildAdminRibbon("Settings");
    }
    private void ManageEmployees() { using var f = new EmployeeForm(); f.ShowDialog(this); }
    #endregion

    #region Sidebar & Ribbon
    private void ReplaceSidebarWithIcons()
    {
        var floating = Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<FloatingSidebar>()).FirstOrDefault();
        var panel = floating ?? new FloatingSidebar { Dock = DockStyle.Left };
        if (floating == null) Controls.Add(panel);
        panel.SuspendLayout(); panel.Controls.Clear(); panel.Padding = new Padding(4, 8, 4, 8); panel.AutoScroll = true;

        Control make(string text, Func<Color, Bitmap> icon, System.Action onClick)
        {
            var btn = new AnimatedIconButton { Width = 204, Height = 44, IconFactory = icon, BaseColor = UiTheme.Colors.Muted, AccentColor = RoleUi.GetAccent("Admin"), HoverScale = 1.02f, Margin = new Padding(8, 4, 8, 4), Text = text, ForeColor = UiTheme.Colors.Foreground, Dock = DockStyle.Top };
            btn.Click += (_, __) => onClick();
            return btn;
        }

        var dash = make("Dashboard", SidebarIcons.Dashboard, () => { BuildAdminRibbon("Dashboard"); ShowDashboard(); });
        var patients = make("Patients", SidebarIcons.Patients, () => { BuildAdminRibbon("Patients"); ShowUsers(); });
        var status = make("Status Report", SidebarIcons.DietPlans, () => { BuildAdminRibbon("StatusReport"); ShowStatusReport(); });
        var employees = make("Employees", SidebarIcons.Patients, () => { BuildAdminRibbon("Employees"); ManageEmployees(); });
        var appt = make("Appointments", SidebarIcons.Appointments, () => { BuildAdminRibbon("Appointments"); ShowAppointments(); });
        foreach (var c in new Control[] { appt, employees, status, patients, dash }) { panel.Controls.Add(c); panel.Controls.SetChildIndex(c, 0); }
        var spacer = new Panel { Dock = DockStyle.Fill }; panel.Controls.Add(spacer); var logout = make("Logout", SidebarIcons.Logout, () => Logout()); logout.Dock = DockStyle.Bottom; panel.Controls.Add(logout); panel.ResumeLayout();
    }

    private void BuildAdminRibbon(string context)
    {
        _ribbon.Controls.Clear(); var accent = RoleUi.GetAccent("Admin");
        Button Add(string text, System.Action onClick)
        {
            var b = new Button { Text = text, AutoSize = true, Tag = "surface" };
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
            b.BackColor = UiTheme.Colors.Surface; b.ForeColor = UiTheme.Colors.Foreground;
            b.Margin = new Padding(6); b.Padding = new Padding(10, 6, 10, 6);
            b.Click += (_, __) => onClick();
            b.MouseEnter += (_, __) => b.ForeColor = accent; b.MouseLeave += (_, __) => b.ForeColor = UiTheme.Colors.Foreground;
            _ribbon.Controls.Add(b); return b;
        }
        if (context == "Patients") { Add("Add", () => AddUser(this, System.EventArgs.Empty)); Add("Edit", () => EditUser(this, System.EventArgs.Empty)); Add("Delete", () => DeleteUser(this, System.EventArgs.Empty)); }
        else if (context == "StatusReport") { Add("Refresh", () => LoadStatusRows()); }
        else if (context == "Appointments") { Add("Book", () => BookAppt(this, System.EventArgs.Empty)); }
        else if (context == "Settings") { Add("Apply", () => ShowSettings()); }
    }
    #endregion

    #region Patients CRUD + MealPlan creation
    private void AddUser(object? s, System.EventArgs e) { using var f = new PatientForm(); f.StartPosition = FormStartPosition.CenterParent; f.ShowDialog(this); LoadUsersIntoList(_txtPatientSearch.Text); RefreshDashboardIfVisible(); }
    private void EditUser(object? s, System.EventArgs e) { if (_lvUsers.SelectedItems.Count == 0 || _lvUsers.SelectedItems[0].Tag is not Patient p) { MessageBox.Show(this, "Select a patient", "Patients", MessageBoxButtons.OK, MessageBoxIcon.Information); return; } using var f = new PatientForm(p.Id); f.StartPosition = FormStartPosition.CenterParent; f.ShowDialog(this); LoadUsersIntoList(_txtPatientSearch.Text); RefreshDashboardIfVisible(); }
    private void DeleteUser(object? s, System.EventArgs e) { if (_lvUsers.SelectedItems.Count == 0) return; if (_lvUsers.SelectedItems[0].Tag is not Patient p) return; if (MessageBox.Show(this, $"Delete {p.Name}?", "Patients", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) { _patients.Patients.Remove(p); _patients.SaveChanges(); LoadUsersIntoList(_txtPatientSearch.Text); RefreshDashboardIfVisible(); } }
    private void CreateMealPlanForPatientToday(Patient p) { using var form = new MealPlanForm(_plans, _foods, p); form.ShowDialog(this); var today = DateOnly.FromDateTime(System.DateTime.Today); var plan = _plans.MealPlans.OrderByDescending(x => x.Id).FirstOrDefault(x => x.PatientId == p.Id && x.Date == today); if (plan != null && plan.Status == MealPlanStatus.Draft) { plan.ConfirmationMode = ConfirmationMode.System; plan.Confirmed = true; plan.ConfirmedAt = DateTime.Now; plan.ConfirmedByUserId = 1; _plans.SaveChanges(); } }
    #endregion

    #region Misc helpers
    private void LoadPatients() { _patients.Database.EnsureCreated(); if (!_patients.Patients.Any()) { _patients.Patients.AddRange(new Patient { Name = "Kamal Perera", Age = 45, Gender = "M", Condition = "Diabetes" }, new Patient { Name = "Nimali Silva", Age = 32, Gender = "F", Condition = "Hypertension" }); _patients.SaveChanges(); } }
    private void Logout() { Close(); Application.OpenForms[0]?.Show(); }
    private static class Prompt { public static string Input(string title, string? value = null) { using var f = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, Font = new Font("Nirmala UI", 10f), FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, MinimumSize = new Size(380, 160) }; var txt = new TextBox { Text = value ?? string.Empty, Dock = DockStyle.Fill }; var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 90 }; var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90 }; var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true }; bottom.Controls.Add(ok); bottom.Controls.Add(cancel); var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(12) }; grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); grid.RowStyles.Add(new RowStyle(SizeType.AutoSize)); grid.Controls.Add(txt, 0, 0); grid.Controls.Add(bottom, 0, 1); f.AcceptButton = ok; f.CancelButton = cancel; f.Controls.Add(grid); UiTheme.Apply(f); return f.ShowDialog() == DialogResult.OK ? txt.Text : string.Empty; } }
    #endregion

    private void RecomputeBaseStats() { _baseUsers = _patients.Patients.Count(); _basePlans = _plans.MealPlans.Count(); _baseVisits = _patients.Appointments.Count(a => a.StartsAt.Date == System.DateTime.Today); }
    private void RefreshStatLabels() { /* placeholder for animated/stat overlays */ }
    private void RefreshDashboardIfVisible() { if (_currentView == ViewKind.Dashboard) ShowDashboard(); }
}
