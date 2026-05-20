using System;
using System.IO;
using Newtonsoft.Json;

namespace DevOpsMonitor.VSExtension.Services
{
    // Persists server URL, auth token, and user info to %LOCALAPPDATA%\DevOpsMonitor\settings.json.
    // Roaming-friendly: no machine-specific data lives here.
    public class SettingsStore
    {
        private static readonly string Path = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DevOpsMonitor", "settings.json");

        public string ServerUrl { get; set; } = "http://localhost:5050";
        public string AuthToken { get; set; }
        public string UserEmail { get; set; }
        public string UserFullName { get; set; }
        public Guid? UserId { get; set; }
        public bool TrackingPaused { get; set; }

        public static SettingsStore Load()
        {
            try
            {
                if (File.Exists(Path))
                {
                    var json = File.ReadAllText(Path);
                    return JsonConvert.DeserializeObject<SettingsStore>(json) ?? new SettingsStore();
                }
            }
            catch { /* fall through to defaults */ }
            return new SettingsStore();
        }

        public void Save()
        {
            try
            {
                var dir = System.IO.Path.GetDirectoryName(Path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(Path, JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch { /* settings save is best-effort */ }
        }

        public void Clear()
        {
            AuthToken = null;
            UserEmail = null;
            UserFullName = null;
            UserId = null;
            Save();
        }

        public bool IsAuthenticated => !string.IsNullOrEmpty(AuthToken) && UserId.HasValue;
    }
}
