using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.Json;

namespace Win_Forms_App.UI
{
    public static class RoleUi
    {
        private const string FileName = "Config/RoleUi.json";

        public class Settings
        {
            public Dictionary<string, string> Accents { get; set; } = new();
        }

        private static Settings _cache;

        static RoleUi()
        {
            _cache = LoadOrCreate();
        }

        public static Color GetAccent(string roleName)
        {
            if (_cache.Accents.TryGetValue(roleName, out var hex) && TryParseColor(hex, out var c))
                return c;
            // defaults
            return roleName switch
            {
                "Admin" => Color.FromArgb(0, 163, 224),
                "Doctor" => Color.FromArgb(76, 175, 80),
                "Nurse" => Color.FromArgb(156, 39, 176),
                _ => Color.FromArgb(0, 163, 224)
            };
        }

        public static void SetAccent(string roleName, Color color)
        {
            _cache.Accents[roleName] = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
            Persist();
        }

        private static Settings LoadOrCreate()
        {
            try
            {
                var path = Path.GetFullPath(FileName);
                var dir = Path.GetDirectoryName(path)!;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var obj = JsonSerializer.Deserialize<Settings>(json);
                    return obj ?? new Settings();
                }
                var s = new Settings
                {
                    Accents = new Dictionary<string, string>
                    {
                        ["Admin"] = "#00A3E0",
                        ["Doctor"] = "#4CAF50",
                        ["Nurse"] = "#9C27B0"
                    }
                };
                File.WriteAllText(path, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
                return s;
            }
            catch { return new Settings(); }
        }

        private static void Persist()
        {
            try
            {
                var path = Path.GetFullPath(FileName);
                File.WriteAllText(path, JsonSerializer.Serialize(_cache, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        private static bool TryParseColor(string? hex, out Color color)
        {
            color = Color.Empty;
            if (string.IsNullOrWhiteSpace(hex)) return false;
            try
            {
                if (hex.StartsWith('#')) hex = hex.Substring(1);
                if (hex.Length == 6)
                {
                    int r = Convert.ToInt32(hex.Substring(0, 2), 16);
                    int g = Convert.ToInt32(hex.Substring(2, 2), 16);
                    int b = Convert.ToInt32(hex.Substring(4, 2), 16);
                    color = Color.FromArgb(r, g, b);
                    return true;
                }
            }
            catch { }
            return false;
        }
    }
}
