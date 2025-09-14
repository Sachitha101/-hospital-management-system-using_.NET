// Topic Tags: Docs+Onboarding; Security+Dependencies
// Role: Lightweight JSON-backed user settings persistence (theme, language, accessibility, dashboard overrides).
// WALKTHROUGH SUMMARY:
// - Static facade over internal Model class serialized to %LocalAppData%/AyurvedApp/settings.json.
// - Encapsulation: external code uses properties; setter saves immediately (simple persistence strategy).
// - Supports admin dashboard override counts (nullable = revert to live DB values).
// - ClearAdminOverrides resets override fields & persists.
// - SaveLastLogin records last role + username + login history for quick re-entry.
// - Thread safety minimal (single-user desktop); for multi-threaded contexts add locking around model mutation.

using System.Text.Json;

namespace Win_Forms_App;

public static class SettingsStore
{
    private sealed class Model
    {
        public string? LastRole { get; set; }
        public string? LastUsername { get; set; }
        public List<string> LoginHistory { get; set; } = new();
        public string Language { get; set; } = "English";
        public string Theme { get; set; } = "Dark";
        public double FontScale { get; set; } = 1.0;

        // Accessibility
        public bool HighContrast { get; set; } = false;

        // Admin dashboard stat overrides (nullable => use live data)
        public int? OverridePatientCount { get; set; }
        public int? OverrideDietPlanCount { get; set; }
        public int? OverrideTodaysAppointments { get; set; }
        public decimal? OverrideSales { get; set; }
    }

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AyurvedApp", "settings.json");

    private static Model _model = LoadInternal();

    public static string? LastRole => _model.LastRole;
    public static string? LastUsername => _model.LastUsername;
    public static IReadOnlyList<string> LoginHistory => _model.LoginHistory;
    public static string Language { get => _model.Language; set { _model.Language = value; Save(); } }
    public static string Theme { get => _model.Theme; set { _model.Theme = value; Save(); } }
    public static double FontScale { get => _model.FontScale; set { _model.FontScale = value; Save(); } }

    // Accessibility
    public static bool HighContrast { get => _model.HighContrast; set { _model.HighContrast = value; Save(); } }

    // Admin overrides
    public static int? OverridePatientCount { get => _model.OverridePatientCount; set { _model.OverridePatientCount = value; Save(); } }
    public static int? OverrideDietPlanCount { get => _model.OverrideDietPlanCount; set { _model.OverrideDietPlanCount = value; Save(); } }
    public static int? OverrideTodaysAppointments { get => _model.OverrideTodaysAppointments; set { _model.OverrideTodaysAppointments = value; Save(); } }
    public static decimal? OverrideSales { get => _model.OverrideSales; set { _model.OverrideSales = value; Save(); } }

    public static void ClearAdminOverrides()
    {
        _model.OverridePatientCount = null;
        _model.OverrideDietPlanCount = null;
        _model.OverrideTodaysAppointments = null;
        _model.OverrideSales = null;
        Save();
    }

    public static void SaveLastLogin(UserRole role, string username)
    {
        _model.LastRole = role.ToString();
        _model.LastUsername = username;
        if (!string.IsNullOrWhiteSpace(username))
        {
            var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm} - {role} - {username}";
            _model.LoginHistory.Insert(0, entry);
            if (_model.LoginHistory.Count > 20) _model.LoginHistory.RemoveAt(_model.LoginHistory.Count - 1);
        }
        Save();
    }

    private static Model LoadInternal()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (!File.Exists(FilePath)) return new Model();
            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<Model>(json) ?? new Model();
        }
        catch { return new Model(); }
    }

    private static void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(_model, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch { /* ignore */ }
    }
}
