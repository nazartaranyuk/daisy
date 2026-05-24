using Microsoft.Win32;
using System.Text.RegularExpressions;

namespace Daisy;

public sealed class SteamGameDetectionService : IGameDetectionService
{
    private const string SteamAppId = "221100";

    public string? DetectGameRoot()
    {
        var steamPath = DetectSteamInstallPath();
        if (steamPath is not null)
        {
            foreach (var library in EnumerateSteamLibraries(steamPath))
            {
                var candidate = Path.Combine(library, "steamapps", "common", "DayZ");
                if (File.Exists(Path.Combine(candidate, "DayZ_x64.exe")))
                    return candidate;
            }
        }

        var fallbacks = new[]
        {
            Environment.CurrentDirectory,
            AppContext.BaseDirectory,
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..")),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", "DayZ"),
        };

        foreach (var candidate in fallbacks)
        {
            var found = WalkUpForFile(candidate, "DayZ_x64.exe");
            if (found is not null) return found;
        }

        return null;
    }

    public string? DetectSteamExe()
    {
        var fromRegistry = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")?.GetValue("SteamExe")?.ToString();
        fromRegistry = fromRegistry?.Replace('/', '\\');
        if (File.Exists(fromRegistry)) return fromRegistry;

        var installPath = DetectSteamInstallPath();
        if (installPath is not null)
        {
            var exe = Path.Combine(installPath, "steam.exe");
            if (File.Exists(exe)) return exe;
        }

        var defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steam.exe");
        return File.Exists(defaultPath) ? defaultPath : null;
    }

    public string? DetectWorkshopContentPath(string gameRoot)
    {
        try
        {
            var dir = new DirectoryInfo(gameRoot);
            while (dir is not null && !dir.Name.Equals("steamapps", StringComparison.OrdinalIgnoreCase))
                dir = dir.Parent;

            if (dir is null) return null;

            var path = Path.Combine(dir.FullName, "workshop", "content", SteamAppId);
            return Directory.Exists(path) ? path : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? DetectSteamInstallPath()
    {
        var keys = new[]
        {
            Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"),
            Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"),
            Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Valve\Steam")
        };

        foreach (var key in keys)
        {
            using (key)
            {
                var value = key?.GetValue("InstallPath")?.ToString();
                if (Directory.Exists(value)) return value;
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateSteamLibraries(string steamInstallPath)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(steamInstallPath) && seen.Add(steamInstallPath))
            yield return steamInstallPath;

        var vdfPath = Path.Combine(steamInstallPath, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdfPath)) yield break;

        string content;
        try { content = File.ReadAllText(vdfPath); }
        catch { yield break; }

        // VDF entries look like: "path"   "G:\\SteamLibrary"
        var matches = Regex.Matches(content, "\"path\"\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
        foreach (Match match in matches)
        {
            var raw = match.Groups[1].Value.Replace("\\\\", "\\");
            if (!string.IsNullOrWhiteSpace(raw) && Directory.Exists(raw) && seen.Add(raw))
                yield return raw;
        }
    }

    private static string? WalkUpForFile(string start, string fileName)
    {
        try
        {
            var dir = new DirectoryInfo(start);
            while (dir is not null)
            {
                if (File.Exists(Path.Combine(dir.FullName, fileName))) return dir.FullName;
                dir = dir.Parent;
            }
        }
        catch { }

        return null;
    }
}
