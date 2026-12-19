using System;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace YszsTools.Services;

public static class ThemeManager
{
    private const string LightTheme = "/Themes/LightTheme.xaml";
    private const string DarkTheme = "/Themes/DarkTheme.xaml";

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YszsTools",
        "settings.json");

    public static bool IsDark { get; private set; }

    public static void Initialize()
    {
        IsDark = LoadPreference();
        Apply(IsDark);
    }

    public static void Toggle()
    {
        Apply(!IsDark);
        SavePreference();
    }

    private static void Apply(bool dark)
    {
        IsDark = dark;
        var dictionaries = Application.Current.Resources.MergedDictionaries;

        for (var i = dictionaries.Count - 1; i >= 0; i--)
        {
            var source = dictionaries[i].Source?.OriginalString;
            if (source is not null &&
                (source.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 source.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)))
            {
                dictionaries.RemoveAt(i);
            }
        }

        dictionaries.Insert(0, new ResourceDictionary
        {
            Source = new Uri(dark ? DarkTheme : LightTheme, UriKind.Relative),
        });
    }

    private static void SavePreference()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new { DarkMode = IsDark }));
        }
        catch
        {
            // Persistence is best-effort; the in-memory toggle still works.
        }
    }

    private static bool LoadPreference()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return false;

            using var document = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            return document.RootElement.TryGetProperty("DarkMode", out var element) &&
                   element.ValueKind == JsonValueKind.True;
        }
        catch
        {
            return false;
        }
    }
}
