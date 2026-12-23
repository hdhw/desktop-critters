using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DesktopCritters;

public static class Quick
{
    public record App(string Name, string AppID);

    const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Dictionary<string, string> Folders = new() { ["downloads"] = "Downloads", ["documents"] = "Personal", ["pictures"] = "My Pictures", ["desktop"] = "Desktop", ["videos"] = "My Video", ["music"] = "My Music" };

    public static (string Kind, string Target)? Parse(string text)
    {
        var match = Regex.Match(text.Trim(), @"\A(?:please\s+|can you\s+)?(open|launch|start|head to|go to|visit)\b[\s,:]*(.+?)[\s!.?]*(?:\bplease\b[\s!.?]*)?\z", Loose);
        if (!match.Success) return null;
        var target = Regex.Replace(match.Groups[2].Value, @"\A(?:up|the|my)\s+", "", Loose);
        var site = Regex.IsMatch(target, @"\A(?:https?://)?(?:[a-z0-9-]+\.)+[a-z]{2,}(?::\d+)?(?:[/?#]\S*)?\z", Loose);
        var file = Regex.IsMatch(target, @"\A[^/]+\.(?:txt|pdf|docx?|xlsx?|pptx?|png|jpe?g|gif|mp[34]|zip|exe|msi|bat|cmd|ps1|py|js|json|md|html?)\z", Loose);
        if (site && !file) return ("site", Regex.IsMatch(target, @"\Ahttps?://", Loose) ? target : "https://" + target);
        if (match.Groups[1].Value.ToLowerInvariant() is "head to" or "go to" or "visit") return null;
        var folder = Regex.Replace(target.ToLowerInvariant(), @"\s+folder\z", "");
        return Folders.ContainsKey(folder) ? ("folder", folder) : ("app", target);
    }

    public static App? Pick(IEnumerable<App> apps, string wanted)
    {
        var usable = apps.Where(a => !a.Name.Contains("uninstall", StringComparison.OrdinalIgnoreCase)).OrderBy(a => a.Name.Length).ToList();
        return usable.Find(a => a.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase))
            ?? usable.Find(a => a.Name.StartsWith(wanted, StringComparison.OrdinalIgnoreCase))
            ?? usable.Find(a => Regex.IsMatch(a.Name, $@"\b{Regex.Escape(wanted)}\b", Loose));
    }

    static void Explore(string place) => Process.Start("explorer.exe", ["shell:" + place]).Dispose();

    // These run without asking, so they are limited to installed apps, known folders and http(s) sites.
    public static async Task<string?> Act(string text)
    {
        if (Parse(text) is not var (kind, target)) return null;
        if (kind == "site")
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
            return $"off to {target} :3";
        }
        if (kind == "folder")
        {
            Explore(Folders[target]);
            return $"opened {target}!";
        }
        var listing = await Shell.Run("ConvertTo-Json -Compress @(Get-StartApps | Select-Object Name, AppID)");
        var start = listing.IndexOf('[');
        if (start < 0 || Pick(JsonSerializer.Deserialize<List<App>>(listing[start..])!, target) is not { } app) return null;
        Explore("AppsFolder\\" + app.AppID);
        return $"opened {app.Name}!";
    }
}
