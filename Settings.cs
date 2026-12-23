using System.Text.Json;
using Microsoft.Win32;

namespace DesktopCritters;

public sealed class Settings
{
    public string? Critter { get; set; }
    public bool Peek { get; set; } = true;
    public bool Dark { get; set; }
    public bool StartupAsked { get; set; }

    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "claude-pet");
    public static readonly string Skins = Path.Combine(Folder, "skins");
    static readonly string FilePath = Path.Combine(Folder, "settings.json");

    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }
}

public static class Startup
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "DesktopCritter";
    static string Command => $"\"{Environment.ProcessPath}\"";

    public static bool Enabled
    {
        get { using var key = Registry.CurrentUser.OpenSubKey(Run); return key?.GetValue(Name) != null; }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(Run);
            if (value) key.SetValue(Name, Command);
            else key.DeleteValue(Name, false);
        }
    }

    // Asks once, and keeps the saved path right if the exe was moved.
    public static void Prepare(Settings settings)
    {
        if (Enabled) Enabled = true;
        else if (!settings.StartupAsked)
            Enabled = MessageBox.Show("Want me to show up whenever you start your PC? :3\n\nYou can change this in my right-click menu.", "Desktop critter", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        if (settings.StartupAsked) return;
        settings.StartupAsked = true;
        settings.Save();
    }
}
