// Topic Tags: Architecture+Domain Logic; Observability+Incidents
// Role: Doctor workflow hub (live queues, diet review, notifications) demonstrating real-time polling & domain surface.
// WALKTHROUGH SUMMARY (per file):
// - Inheritance: DoctorDashboard : Form (custom screen deriving from WinForms base class)
// - Composition: Holds many control instances as private readonly fields
// - Events: Lambdas subscribed to Click, Tick, SelectedIndexChanged for reactive UI
// - Timer-driven polling: _liveTimer facilitates pseudo real-time updates (no async / sockets)
// - LINQ patterns: filtering, ordering, projections, ToList materialization
// - Records: local Notification record for immutable lightweight messages
// - State tracking: HashSet<int> caches to highlight newly arrived data
// - Theming: UiTheme.Apply invoked after layout changes to restyle new controls

using System.Drawing;
using System.Windows.Forms;
using Win_Forms_App.Data;
using Win_Forms_App.UI;
using System.Linq;
using System.Collections.Generic;
using System.Media;

namespace Win_Forms_App;

public class DoctorDashboard : Form // Inherits Form (parent -> child relationship)
{
    // DbContext fields (encapsulate data access) - kept private to guard invariants
    private readonly PatientsContext _patients = new();
    private readonly DietContext _diet = new(); // unified diet + meal plan context

    // Enum (closed set of view states) improves readability vs magic strings
    private enum DocView { Dashboard, Patients, Appointments, Diet, Notifications }
    private DocView _view = DocView.Dashboard; // current active view state

    // UI composition (fields so multiple methods can mutate them)
    private readonly Panel _header = new() { Dock = DockStyle.Top, Height = 64 };
    private readonly AnimatedHeaderLabel _brand = new() { Text = "Doctor" }; // Custom control with animation
    private readonly FlowLayoutPanel _headerRight = new() { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
    private readonly FloatingSidebar _sidebar = new() { Dock = DockStyle.Left, Width = 220 };
    private readonly FlowLayoutPanel _ribbon = new() { Dock = DockStyle.Top, Height = 44, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Tag = "surface" };
    private readonly TextBox _txtSearch = new() { Width = 420, PlaceholderText = "Search patients" };
    private readonly Panel _content = new() { Dock = DockStyle.Fill };
    private readonly ListView _lvQueue = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
    private readonly ListView _lvPatients = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
    private readonly ListView _lvDetails = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private Shared.MedicalHistoryPanel _history = new(); // Reusable custom panel (composition)
    private readonly ListView _lvDietQueue = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
    private readonly ListView _lvDietItems = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private readonly Button _btnDietOpen = new() { Text = "Open Review", Tag = "primary", Width = 220, Height = 40 };
    private readonly Button _btnDietClear = new() { Text = "Clear Selected", Tag = "danger", Width = 160, Height = 40 };
    private readonly ComboBox _cmbDietDoctor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly DateTimePicker _dietFrom = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _dietTo = new() { Format = DateTimePickerFormat.Short };

    // Timer: periodic polling (simplistic alternative to push / SignalR)
    private readonly System.Windows.Forms.Timer _liveTimer = new() { Interval = 5000 }; // 5s cadence

    // HashSets: O(1) membership checks to decide what is "new" for highlight / notification
    private HashSet<int> _lastApptIds = new();
    private HashSet<int> _lastDietEntryIds = new();
    private HashSet<int> _lastMealPlanIds = new();

    // Notification model: local immutable record (concise POCO) + accumulation list
    private readonly ListView _lvNotifications = new() { View = View.Details, FullRowSelect = false, Dock = DockStyle.Fill };
    private record Notification(System.DateTime When, string Type, string Message); // record gives value-like equality & deconstruction
    private readonly List<Notification> _notifications = new();
    private int _unreadNotifications; // simple counter for window title badge

    public DoctorDashboard() // Constructor: sets up baseline UI + event subscriptions
    {
        Text = "AyurCare - Doctor"; // Form property
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Nirmala UI", 11f); // Consistent typography
        MinimumSize = new Size(1100, 720);
        WindowState = FormWindowState.Maximized;

        BuildHeader();
        BuildSidebar();
        BuildRibbon();

        // Control tree assembly (order matters for docking stacking)
        Controls.Add(_content);
        Controls.Add(_ribbon);
        Controls.Add(_sidebar);
        Controls.Add(_header);

        UiTheme.Apply(this); // Central theming pass
        _brand.Start();      // Kick off underline animation (custom control behavior)

        // Event wiring (+= lambda). Shows use of closures over fields.
        Load += (_, __) => { LoadQueue(); LoadPatients(); CacheMealPlans(); LoadDashboardSnapshot(); ShowView(DocView.Dashboard); StartLive(); };
        _liveTimer.Tick += (_, __) => LiveRefresh(); // polling loop
    }

    private void CacheMealPlans() => _lastMealPlanIds = _diet.MealPlans.Select(m => m.Id).ToHashSet();
    private void StartLive() => _liveTimer.Start();

    // Core polling loop: resilient (try/catch) and minimal side effects
    private void LiveRefresh()
    {
        try
        {
            var newAppts = RefreshAppointmentsHighlight(_view == DocView.Dashboard || _view == DocView.Appointments);
            if (newAppts.Count > 0)
            {
                foreach (var a in newAppts)
                {
                    var p = _patients.Patients.FirstOrDefault(x => x.Id == a.PatientId);
                    PushNotification("Appointment", $"{a.StartsAt:HH:mm} - {(p?.Name ?? ("Patient #" + a.PatientId))}"); // string interpolation + null coalescing style
                }
                if (_view == DocView.Dashboard) LoadDashboardSnapshot();
                SystemSounds.Asterisk.Play(); // audible feedback
            }

            if (_view is DocView.Diet or DocView.Dashboard or DocView.Notifications) // pattern matching 'is'
            {
                var newDiet = RefreshDietHighlight();
                if (newDiet.Count > 0)
                {
                    foreach (var d in newDiet)
                    {
                        var p = _patients.Patients.FirstOrDefault(x => x.Id == d.PatientId);
                        PushNotification("Diet Intake", $"Submitted for {(p?.Name ?? ("Patient #" + d.PatientId))} • {d.Date}");
                    }
                    if (_view == DocView.Diet) LoadDietQueue();
                    SystemSounds.Asterisk.Play();
                }
            }

            var newMealPlans = RefreshMealPlans();
            if (newMealPlans.Count > 0)
            {
                foreach (var mp in newMealPlans)
                {
                    var p = _patients.Patients.FirstOrDefault(x => x.Id == mp.PatientId);
                    PushNotification("Meal Plan", $"Plan created for {(p?.Name ?? ("Patient #" + mp.PatientId))} • {mp.Date}");
                }
                if (_view == DocView.Dashboard) LoadDashboardSnapshot();
                SystemSounds.Asterisk.Play();
            }
        }
        catch { /* fail-soft: avoid UI crash, trade-off = hidden errors */ }
    }

    // Notification accumulation + view refresh if user currently on notifications
    private void PushNotification(string type, string message)
    {
        _notifications.Add(new Notification(System.DateTime.Now, type, message));
        if (_notifications.Count > 200) _notifications.RemoveRange(0, _notifications.Count - 200); // ring buffer trimming
        _unreadNotifications++;
        UpdateSidebarNotificationBadge();
        if (_view == DocView.Notifications) BuildNotificationsView();
    }

    private void UpdateSidebarNotificationBadge()
    {
        var baseTitle = "AyurCare - Doctor";
        Text = _unreadNotifications > 0 ? baseTitle + " (" + _unreadNotifications + " new)" : baseTitle;
    }

    // Simple diff detection using HashSet -> List difference
    private List<MealPlan> RefreshMealPlans()
    {
        var all = _diet.MealPlans.ToList();
        var newOnes = all.Where(m => !_lastMealPlanIds.Contains(m.Id)).ToList();
        _lastMealPlanIds = all.Select(m => m.Id).ToHashSet();
        return newOnes;
    }

    private List<Appointment> RefreshAppointmentsHighlight(bool updateVisual)
    {
        var today = System.DateTime.Today;
        var appts = _patients.Appointments.Where(a => a.StartsAt.Date == today).OrderBy(a => a.StartsAt).Take(200).ToList();
        var newOnes = appts.Where(a => !_lastApptIds.Contains(a.Id)).ToList();
        if (updateVisual && newOnes.Count > 0) LoadQueue();
        _lastApptIds = appts.Select(a => a.Id).ToHashSet();
        return newOnes;
    }

    private List<DietEntry> RefreshDietHighlight()
    {
        var pending = _diet.DietEntries.Where(d => d.SubmittedToDoctor).OrderByDescending(d => d.Date).Take(400).ToList();
        var newOnes = pending.Where(d => !_lastDietEntryIds.Contains(d.Id)).ToList();
        if (newOnes.Count > 0 && (_view == DocView.Diet)) LoadDietQueue();
        _lastDietEntryIds = pending.Select(d => d.Id).ToHashSet();
        return newOnes;
    }

    // Factory method: creates a consistently styled animated button
    private AnimatedIconButton IconBtn(string text, Func<Color, Bitmap> icon)
    {
        return new AnimatedIconButton
        {
            Width = _sidebar.Width - 16,
            Height = 44,
            IconFactory = icon,
            BaseColor = UiTheme.Colors.Muted,
            AccentColor = RoleUi.GetAccent("Doctor"),
            HoverScale = 1.02f,
            Margin = new Padding(8, 4, 8, 4),
            Text = text,
            ForeColor = UiTheme.Colors.Foreground
        };
    }

    private void BuildHeader()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(_brand, 0, 0);
        _header.Controls.Clear();
        _header.Controls.Add(layout);
    }

    private void BuildSidebar()
    {
        _sidebar.Controls.Clear();
        var dash = IconBtn("Dashboard", SidebarIcons.Dashboard);
        var pats = IconBtn("Patients", SidebarIcons.Patients);
        var appt = IconBtn("Appointments", SidebarIcons.Appointments);
        var diet = IconBtn("Diet", SidebarIcons.DietPlans);
        var notif = IconBtn("Notifications", SidebarIcons.Bell);
        var logout = IconBtn("Logout", SidebarIcons.Logout);

        // Add top-docked in reverse so last inserted appears at top index 0 (SetChildIndex used) – pattern for ordered stacking
        foreach (var c in new Control[] { dash, pats, appt, diet, notif }) { c.Dock = DockStyle.Top; _sidebar.Controls.Add(c); _sidebar.Controls.SetChildIndex(c, 0); }
        logout.Dock = DockStyle.Bottom; _sidebar.Controls.Add(logout);

        // Event subscription (lambda closures)
        logout.Click += (_, __) => { Close(); Application.OpenForms[0]?.Show(); };
        dash.Click += (_, __) => ShowView(DocView.Dashboard);
        pats.Click += (_, __) => ShowView(DocView.Patients);
        appt.Click += (_, __) => ShowView(DocView.Appointments);
        diet.Click += (_, __) => ShowView(DocView.Diet);
        notif.Click += (_, __) => { _unreadNotifications = 0; UpdateSidebarNotificationBadge(); ShowView(DocView.Notifications); };
    }

    private void BuildRibbon()
    {
        _ribbon.Controls.Clear();
        if (_view == DocView.Patients)
        {
            var searchPill = new Panel { Width = 520, Height = 36, Padding = new Padding(12, 6, 12, 6), Margin = new Padding(8, 4, 8, 4) };
            searchPill.BackColor = UiTheme.Colors.Input; searchPill.ForeColor = UiTheme.Colors.Foreground;
            searchPill.Paint += (_, pe) =>
            {
                var g = pe.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; // smoother curves
                using var path = Rounded(new Rectangle(0, 0, searchPill.Width - 1, searchPill.Height - 1), 18);
                using var br = new SolidBrush(UiTheme.Colors.Input);
                using var pen = new Pen(UiTheme.Colors.Border);
                g.FillPath(br, path); g.DrawPath(pen, path);
            };
            _txtSearch.BorderStyle = BorderStyle.None; _txtSearch.Dock = DockStyle.Fill; _txtSearch.BackColor = UiTheme.Colors.Input; _txtSearch.ForeColor = UiTheme.Colors.Foreground;
            _txtSearch.TextChanged += (_, __) => { if (_view == DocView.Patients) LoadPatients(); };
            searchPill.Controls.Add(_txtSearch);
            _ribbon.Controls.Add(searchPill);
        }
    }

    private static System.Drawing.Drawing2D.GraphicsPath Rounded(Rectangle r, int radius)
    {
        int d = radius * 2; var gp = new System.Drawing.Drawing2D.GraphicsPath();
        gp.StartFigure(); gp.AddArc(r.X, r.Y, d, d, 180, 90); gp.AddArc(r.Right - d, r.Y, d, d, 270, 90); gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90); gp.CloseFigure(); return gp;
    }

    // View swapping: clears content placeholder then delegates to build-specific method.
    private void ShowView(DocView view)
    {
        _view = view; _content.Controls.Clear(); BuildRibbon();
        switch (view)
        {
            case DocView.Dashboard:
                _brand.Text = "Dashboard"; BuildDashboardView(); break;
            case DocView.Patients:
                _brand.Text = "Patients"; BuildPatientsView(); break;
            case DocView.Appointments:
                _brand.Text = "Appointments"; BuildAppointmentsView(); break;
            case DocView.Diet:
                _brand.Text = "Diet"; BuildDietView(); break;
            case DocView.Notifications:
                _brand.Text = "Notifications"; BuildNotificationsView(); break;
        }
        UiTheme.Apply(this); // re-run theming for newly injected controls
    }

    private void BuildDashboardView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(16) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

        var qBox = new GroupBox { Text = "Today's Queue", Dock = DockStyle.Fill, Tag = "surface" };
        _lvQueue.Columns.Clear(); _lvQueue.Columns.Add("Time", 120); _lvQueue.Columns.Add("Patient", 200); _lvQueue.Columns.Add("Status", 100);
        qBox.Controls.Add(_lvQueue);
        root.Controls.Add(qBox, 0, 0);

        var right = new GroupBox { Text = "Snapshot", Dock = DockStyle.Fill, Tag = "surface" };
        _lvDetails.Columns.Clear(); _lvDetails.Columns.Add("Type", 140); _lvDetails.Columns.Add("Info", 380);
        right.Controls.Add(_lvDetails);
        root.Controls.Add(right, 1, 0);

        _content.Controls.Add(root);
        LoadDashboardSnapshot();
    }

    private void LoadDashboardSnapshot()
    {
        _lvDetails.BeginUpdate();
        _lvDetails.Items.Clear();

        var today = System.DateTime.Today;
        var apptCount = _patients.Appointments.Count(a => a.StartsAt.Date == today); // LINQ Count predicate
        var pendingDiet = _diet.DietEntries.Count(d => d.SubmittedToDoctor);
        var mealPlansToday = _diet.MealPlans.Count(m => m.Date == DateOnly.FromDateTime(today));

        if (apptCount == 0 && pendingDiet == 0 && mealPlansToday == 0)
        {
            _lvDetails.Items.Add(new ListViewItem(new[] { "Status", "No live data yet. Waiting for activity..." }) { ForeColor = Color.Gray });
            _lvDetails.Items.Add(new ListViewItem(new[] { "Tip", "Create a Meal Plan in Nurse view to see updates here." }) { ForeColor = Color.Gray });
        }
        else
        {
            _lvDetails.Items.Add(new ListViewItem(new[] { "Appointments", apptCount.ToString() }));
            _lvDetails.Items.Add(new ListViewItem(new[] { "Pending Diet Reviews", pendingDiet.ToString() }) { ForeColor = pendingDiet > 0 ? Color.Orange : UiTheme.Colors.Foreground });
            _lvDetails.Items.Add(new ListViewItem(new[] { "Meal Plans Today", mealPlansToday.ToString() }));

            var latestPlan = _diet.MealPlans.OrderByDescending(m => m.Date).FirstOrDefault();
            if (latestPlan != null)
            {
                var patient = _patients.Patients.FirstOrDefault(p => p.Id == latestPlan.PatientId);
                _lvDetails.Items.Add(new ListViewItem(new[] { "Latest Plan", (patient?.Name ?? ("Patient #" + latestPlan.PatientId)) + " • " + latestPlan.Date }) );
            }
            var latestEntry = _diet.DietEntries.Where(d => d.SubmittedToDoctor).OrderByDescending(d => d.Date).FirstOrDefault();
            if (latestEntry != null)
            {
                var p = _patients.Patients.FirstOrDefault(x => x.Id == latestEntry.PatientId);
                _lvDetails.Items.Add(new ListViewItem(new[] { "Awaiting Review", (p?.Name ?? ("Patient #" + latestEntry.PatientId)) + " • " + latestEntry.Date }) { ForeColor = Color.OrangeRed });
            }
        }
        _lvDetails.EndUpdate();
    }

    private void BuildPatientsView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(16) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));

        var pBox = new GroupBox { Text = "Patients", Dock = DockStyle.Fill, Tag = "surface" };
        _lvPatients.Columns.Clear(); _lvPatients.Columns.Add("Name", 200); _lvPatients.Columns.Add("Age", 60); _lvPatients.Columns.Add("Gender", 80); _lvPatients.Columns.Add("Condition", 180);
        pBox.Controls.Add(_lvPatients);
        root.Controls.Add(pBox, 0, 0);

        var right = new TabControl { Dock = DockStyle.Fill };
        var tabHistory = new TabPage("Medical History");
        var tabSnapshot = new TabPage("Snapshot");
        tabHistory.Controls.Add(_history);
        tabSnapshot.Controls.Add(_lvDetails);
        right.TabPages.Add(tabHistory); right.TabPages.Add(tabSnapshot);
        root.Controls.Add(right, 1, 0);

        _content.Controls.Add(root);

        _lvPatients.SelectedIndexChanged -= OnPatientSelected; // ensure single subscription
        _lvPatients.SelectedIndexChanged += OnPatientSelected;
    }

    private void BuildAppointmentsView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Padding = new Padding(16) };
        var qBox = new GroupBox { Text = "Today's Queue", Dock = DockStyle.Fill, Tag = "surface" };
        _lvQueue.Columns.Clear(); _lvQueue.Columns.Add("Time", 120); _lvQueue.Columns.Add("Patient", 200); _lvQueue.Columns.Add("Status", 100);
        qBox.Controls.Add(_lvQueue);
        root.Controls.Add(qBox, 0, 0);
        _content.Controls.Add(root);
    }

    private void BuildDietView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(16) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        filters.Controls.Add(new Label { Text = "Doctor:", AutoSize = true, Margin = new Padding(0,8,8,8) });
        _cmbDietDoctor.DisplayMember = "Username"; _cmbDietDoctor.ValueMember = "Id";
        using (var emp = new EmployeesContext())
        {
            var doctors = (from d in emp.Doctors join u in emp.Users on d.UserId equals u.Id select new { Id = d.Id, Username = u.Username }).ToList();
            _cmbDietDoctor.DataSource = doctors;
        }
        filters.Controls.Add(_cmbDietDoctor);
        filters.Controls.Add(new Label { Text = "From:", AutoSize = true, Margin = new Padding(16,8,8,8) }); filters.Controls.Add(_dietFrom);
        filters.Controls.Add(new Label { Text = "To:", AutoSize = true, Margin = new Padding(16,8,8,8) }); filters.Controls.Add(_dietTo);
        var btnApply = new Button { Text = "Apply" }; btnApply.Click += (_, __) => LoadDietQueue(); filters.Controls.Add(btnApply);
        root.Controls.Add(filters, 0, 0); root.SetColumnSpan(filters, 2);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        actions.Controls.Add(_btnDietOpen);
        actions.Controls.Add(_btnDietClear);
        root.Controls.Add(actions, 0, 1); root.SetColumnSpan(actions, 2);

        var qBox = new GroupBox { Text = "Diet Review Queue", Dock = DockStyle.Fill, Tag = "surface" };
        _lvDietQueue.Columns.Clear(); _lvDietQueue.Columns.Add("Date", 120); _lvDietQueue.Columns.Add("Patient", 220); _lvDietQueue.Columns.Add("Items", 100);
        _lvDietQueue.MultiSelect = true;
        qBox.Controls.Add(_lvDietQueue); root.Controls.Add(qBox, 0, 2);

        var dBox = new GroupBox { Text = "Intake Details", Dock = DockStyle.Fill, Tag = "surface" };
        _lvDietItems.Columns.Clear(); _lvDietItems.Columns.Add("Item", 240); _lvDietItems.Columns.Add("Portion", 120);
        dBox.Controls.Add(_lvDietItems); root.Controls.Add(dBox, 1, 2);

        _content.Controls.Add(root);

        // Rebind events (idempotent pattern)
        _lvDietQueue.SelectedIndexChanged -= OnDietSelected; _lvDietQueue.SelectedIndexChanged += OnDietSelected;
        _btnDietOpen.Click -= OpenDietDialog; _btnDietOpen.Click += OpenDietDialog;
        _btnDietClear.Click -= ClearSelectedDietReviews; _btnDietClear.Click += ClearSelectedDietReviews;

        _dietFrom.Value = System.DateTime.Today.AddDays(-7); _dietTo.Value = System.DateTime.Today;
        LoadDietQueue();
    }

    private void BuildNotificationsView()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Padding = new Padding(16) };
        var box = new GroupBox { Text = "Recent Notifications", Dock = DockStyle.Fill, Tag = "surface" };
        _lvNotifications.Columns.Clear(); _lvNotifications.Columns.Add("When", 160); _lvNotifications.Columns.Add("Type", 140); _lvNotifications.Columns.Add("Message", 480);
        box.Controls.Add(_lvNotifications);
        root.Controls.Add(box, 0, 0);
        _content.Controls.Add(root);
        LoadNotificationsList();
    }

    private void LoadNotificationsList()
    {
        _lvNotifications.BeginUpdate();
        _lvNotifications.Items.Clear();
        foreach (var n in _notifications.OrderByDescending(n => n.When).Take(300))
        {
            var lvi = new ListViewItem(new[] { n.When.ToString("g"), n.Type, n.Message });
            _lvNotifications.Items.Add(lvi);
        }
        _lvNotifications.EndUpdate();
    }

    private void OnPatientSelected(object? sender, System.EventArgs e)
    {
        LoadDetails(); // refresh snapshot block
        if (_lvPatients.SelectedItems.Count > 0 && _lvPatients.SelectedItems[0].Tag is Patient p)
            _history.LoadFor(p.Id); // delegate to custom panel
    }

    private void OnDietSelected(object? sender, System.EventArgs e)
    {
        _lvDietItems.Items.Clear();
        if (_lvDietQueue.SelectedItems.Count == 0 || _lvDietQueue.SelectedItems[0].Tag is not DietEntry de) return;
        foreach (var it in _diet.DietEntryItems.Where(x => x.DietEntryId == de.Id).ToList())
        {
            var food = _diet.Set<FoodItem>().FirstOrDefault(f => f.Id == it.FoodItemId);
            _lvDietItems.Items.Add(new ListViewItem(new[] { food?.Name ?? ("Food #" + it.FoodItemId), it.Portion.ToString("F1") }));
        }
    }

    private void OpenDietDialog(object? sender, System.EventArgs e)
    {
        using var f = new Doctor.DietReviewForm(); // using => deterministic dispose (IDisposable pattern)
        f.ShowDialog(this); // modal
        LoadDietQueue(); _lvDietItems.Items.Clear();
    }

    private void ClearSelectedDietReviews(object? sender, System.EventArgs e)
    {
        if (_lvDietQueue.SelectedItems.Count == 0) { MessageBox.Show(this, "Select one or more entries to clear.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        var confirm = MessageBox.Show(this, "Clear selected reviews from the queue? This won’t delete data, only remove them from Pending.", "Clear Reviews", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
        if (confirm != DialogResult.OK) return;

        var ids = _lvDietQueue.SelectedItems.Cast<ListViewItem>().Select(i => ((DietEntry)i.Tag).Id).ToList();
        try
        {
            var entries = _diet.DietEntries.Where(d => ids.Contains(d.Id)).ToList();
            foreach (var e2 in entries) e2.SubmittedToDoctor = false; // business flag reset
            _diet.SaveChanges();
            LoadDietQueue(); _lvDietItems.Items.Clear();
        }
        catch
        {
            MessageBox.Show(this, "Failed to clear selected reviews.", "Diet", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadQueue()
    {
        _lvQueue.Items.Clear();
        var today = System.DateTime.Today;
        var list = _patients.Appointments.Where(a => a.StartsAt.Date == today).OrderBy(a => a.StartsAt).Take(100).ToList();
        foreach (var a in list)
        {
            var p = _patients.Patients.FirstOrDefault(x => x.Id == a.PatientId);
            if (p == null) continue; // defensive null check
            var lvi = new ListViewItem(new[] { a.StartsAt.ToString("HH:mm"), p.Name, a.Status.ToString() }) { Tag = a };
            if (!_lastApptIds.Contains(a.Id)) lvi.BackColor = Color.FromArgb(40, 90, 160); // highlight new arrival
            _lvQueue.Items.Add(lvi);
        }
        _lastApptIds = list.Select(a => a.Id).ToHashSet();
    }

    private void LoadPatients()
    {
        _lvPatients.Items.Clear();
        var q = _patients.Patients.AsQueryable(); // deferred execution
        var filter = _txtSearch.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(filter)) q = q.Where(p => p.Name.Contains(filter) || p.Condition.Contains(filter));
        foreach (var p in q.OrderBy(p => p.Name).ToList())
            _lvPatients.Items.Add(new ListViewItem(new[] { p.Name, p.Age.ToString(), p.Gender, p.Condition }) { Tag = p });
    }

    private void LoadDietQueue()
    {
        _lvDietQueue.Items.Clear();
        var q = _diet.DietEntries.Where(d => d.SubmittedToDoctor);

        if (_cmbDietDoctor.SelectedItem != null)
        {
            var docId = (int)_cmbDietDoctor.SelectedValue;
            q = q.Where(d => d.AssignedDoctorId == null || d.AssignedDoctorId == docId);
        }

        System.DateTime fromDt = _dietFrom.Value.Date; System.DateTime toDt = _dietTo.Value.Date;
        DateOnly from = DateOnly.FromDateTime(fromDt); DateOnly to = DateOnly.FromDateTime(toDt);
        q = q.Where(d => d.Date >= from && d.Date <= to);

        var list = q.OrderByDescending(d => d.Date).Take(300).ToList();
        foreach (var de in list)
        {
            var p = _patients.Patients.FirstOrDefault(x => x.Id == de.PatientId);
            int itemCount = _diet.DietEntryItems.Count(i => i.DietEntryId == de.Id);
            var lvi = new ListViewItem(new[] { de.Date.ToString(), p?.Name ?? ($"Patient #{de.PatientId}"), itemCount.ToString() }) { Tag = de };
            if (!_lastDietEntryIds.Contains(de.Id)) lvi.BackColor = Color.FromArgb(40, 90, 160);
            _lvDietQueue.Items.Add(lvi);
        }
        _lastDietEntryIds = list.Select(d => d.Id).ToHashSet();
        _lvDietItems.Items.Clear();
    }

    private void LoadDetails()
    {
        _lvDetails.Items.Clear();
        if (_lvPatients.SelectedItems.Count == 0 || _lvPatients.SelectedItems[0].Tag is not Patient p) return;
        var lastRx = _patients.Prescriptions.Where(r => r.PatientId == p.Id).OrderByDescending(r => r.Date).FirstOrDefault();
        if (lastRx != null)
            _lvDetails.Items.Add(new ListViewItem(new[] { "Prescription", lastRx.DrugName + (string.IsNullOrWhiteSpace(lastRx.Dosage) ? string.Empty : (" • " + lastRx.Dosage)) }));
        var lastVitals = _patients.VitalRecords.Where(v => v.PatientId == p.Id).OrderByDescending(v => v.RecordedAt).FirstOrDefault();
        if (lastVitals != null)
            _lvDetails.Items.Add(new ListViewItem(new[] { "Vitals", $"{lastVitals.RecordedAt:g} • {lastVitals.TemperatureC:F1}°C • HR {lastVitals.HeartRate}" }));
        var todays = DateOnly.FromDateTime(System.DateTime.Today);
        var de = _diet.DietEntries.FirstOrDefault(d => d.PatientId == p.Id && d.Date == todays && d.SubmittedToDoctor);
        if (de != null)
            _lvDetails.Items.Add(new ListViewItem(new[] { "Diet", "Nurse submitted intake for review (today)" }));
    }
}
