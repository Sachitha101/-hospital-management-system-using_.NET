// Topic Tags: Architecture+Domain Logic; Release+Governance; Security+Dependencies
// Role: Application entry/startup bootstrap (high DPI, exception handling, DB init, navigation). Short and critical path.
// WALKTHROUGH: This static Program class is the single entry point (Main). Demonstrates: static class, STAThread attribute, WinForms boot sequence, defensive try/catch, background service start.

using System.Runtime.CompilerServices; // (not used directly now but example of referencing runtime helpers)
using System.Text.RegularExpressions;   // Used by ValidateDatabaseFiles for pattern extraction
using Microsoft.Data.SqlClient;          // To detect/format SQL exceptions

namespace Win_Forms_App
{
    // Application entry point + global startup / safety logic
    internal static class Program // static => no instances; only holds entry + helpers
    {
        /// <summary>
        ///  Main STA thread. Boots WinForms, validates DB, initializes schema, launches Welcome screen.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // WinForms + High DPI initialization sequence (framework helpers)
            ApplicationConfiguration.Initialize(); // .NET 6+ auto config
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2); // multi?monitor DPI awareness
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // C# try/catch pattern: attempt DB boot, show friendly message if anything fails
            try
            {
                // Create / migrate databases + seed defaults
                Data.DatabaseInitializer.Initialize(); // central schema patch + EnsureCreated calls
            }
            catch (SqlException ex) { ShowFatal(ex, "Database initialization failed"); return; }
            catch (Exception ex)   { ShowFatal(ex, "Startup failed"); return; }

            // Fire-and-forget background timer service (no await used in this synchronous design)
            try { Services.ReminderScheduler.Start(); } catch { /* swallow: non-critical */ }

            // Icon resource lifetime managed; disposed on exit
            var appIcon = UI.AppBranding.GetAppIcon();
            Application.ApplicationExit += (_, __) => appIcon?.Dispose();
            using (var dummy = new Form()) { dummy.Icon = appIcon; } // forces early icon display in taskbar

            // Show root navigation (user chooses role / login path)
            var welcome = new WelcomeForm { Icon = appIcon };
            Application.Run(welcome); // message loop begins here; call blocks until app exits all forms
        }

        // Helper showcases: exception pattern matching (is SqlException), string building, UI dialog feedback.
        private static void ShowFatal(Exception ex, string? title = null)
        {
            try
            {
                string caption = title ?? "Unexpected error"; // null-coalescing operator
                string msg = ex is SqlException sql ? $"SQL Error {sql.Number}: {sql.Message}" : ex.Message; // pattern matching + ternary style using `is`
                if (ex.InnerException != null) msg += "\n\nInner: " + ex.InnerException.Message; // basic composition
                MessageBox.Show(msg, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { /* avoid recursive crash if UI inaccessible */ }
        }

        // Demonstrates: returning bool with out parameter, Regex usage, path normalization, incremental foreach.
        private static bool ValidateDatabaseFiles(out string missingPath)
        {
            missingPath = string.Empty; // out var must be assigned before returning
            string[] conns = new[] // array of connection strings from static config class
            {
                Data.DbConnections.Patients,
                Data.DbConnections.Employees,
                Data.DbConnections.Foods,
                Data.DbConnections.Diet,
                Data.DbConnections.Importent,
                Data.DbConnections.Log,
                Data.DbConnections.Medical
            };
            foreach (var c in conns)
            {
                // LINQ not used here intentionally for clarity (simple loop is cheaper + explicit)
                var m = Regex.Match(c, "AttachDbFilename=([^;]+)", RegexOptions.IgnoreCase); // capture group 1 => file path
                if (!m.Success) continue;
                var p = m.Groups[1].Value.Trim('"');
                if (p.StartsWith("|DataDirectory|", StringComparison.OrdinalIgnoreCase))
                {
                    // Replace substitution token with AppDomain data directory (set elsewhere)
                    var dd = (AppDomain.CurrentDomain.GetData("DataDirectory") as string) ?? AppContext.BaseDirectory;
                    var rel = p.Replace("|DataDirectory|", string.Empty).TrimStart('\\', '/');
                    p = Path.Combine(dd, rel);
                }
                if (!System.IO.File.Exists(p)) { missingPath = p; return false; } // early return pattern
            }
            return true; // all present
        }
    }
}