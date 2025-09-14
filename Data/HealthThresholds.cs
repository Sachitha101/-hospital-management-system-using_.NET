using System;
using System.IO;
using System.Text.Json;

namespace Win_Forms_App.Data
{
    public sealed class HealthThresholds
    {
        public double MinTempC { get; set; } = 36.0;
        public double MaxTempC { get; set; } = 37.5;
        public int MinHeartRate { get; set; } = 60;
        public int MaxHeartRate { get; set; } = 100;
        public int MinSystolic { get; set; } = 90;
        public int MaxSystolic { get; set; } = 140;
        public int MinDiastolic { get; set; } = 60;
        public int MaxDiastolic { get; set; } = 90;

        public static HealthThresholds Current { get; private set; } = Load();

        public static HealthThresholds Load()
        {
            try
            {
                var path = Path.Combine(AppContext.BaseDirectory, "health-thresholds.json");
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var cfg = JsonSerializer.Deserialize<HealthThresholds>(json);
                    if (cfg != null) return cfg;
                }
            }
            catch
            {
                // ignore and fall back to defaults
            }
            return new HealthThresholds();
        }
    }
}
