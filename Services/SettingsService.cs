using System;
using System.IO;
using System.Text.Json;

namespace AutoDocxGenerator.Services
{
    public class UserSettings
    {
        public double ImageDimensionValue { get; set; } = 15.0;
        public double ImageWidthValue { get => ImageDimensionValue; set => ImageDimensionValue = value; }
        public int SelectedDimensionModeIndex { get; set; } = 0; // 0 = BasedOnWidth, 1 = BasedOnHeight
        public bool UseInches { get; set; } = false; // false = cm, true = inch
        public int SelectedLayoutIndex { get; set; } = 0;
        public int SelectedMarginIndex { get; set; } = 0;
        public string OutputPath { get; set; } = string.Empty;
        public int PreviewColumns { get; set; } = 4;
    }

    public interface ISettingsService
    {
        UserSettings LoadSettings();
        void SaveSettings(UserSettings settings);
    }

    public class SettingsService : ISettingsService
    {
        private readonly string _settingsFilePath;

        public SettingsService()
        {
            string appDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AutoDocxGenerator");

            if (!Directory.Exists(appDataFolder))
            {
                Directory.CreateDirectory(appDataFolder);
            }

            _settingsFilePath = Path.Combine(appDataFolder, "user_settings.json");
        }

        public UserSettings LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    string json = File.ReadAllText(_settingsFilePath);
                    var settings = JsonSerializer.Deserialize<UserSettings>(json);
                    if (settings != null)
                    {
                        return settings;
                    }
                }
            }
            catch (Exception)
            {
                // Fallback to defaults
            }

            return new UserSettings();
        }

        public void SaveSettings(UserSettings settings)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(settings, options);
                File.WriteAllText(_settingsFilePath, json);
            }
            catch (Exception)
            {
                // Ignore write errors
            }
        }
    }
}
