using System.Diagnostics;
using System.Text;

namespace Daisy;

public sealed class SteamGameLaunchService : IGameLaunchService
{
    private const string SteamAppId = "221100";

    public string Launch(LaunchOptions options)
    {
        if (!Directory.Exists(options.GameRoot))
            throw new InvalidOperationException("Set a valid DayZ folder in Settings.");

        var args = BuildGameArguments(options, includePassword: true);
        var steamExe = !string.IsNullOrWhiteSpace(options.SteamExe) && File.Exists(options.SteamExe)
            ? options.SteamExe : null;
        var dayzExe = Path.Combine(options.GameRoot, "DayZ_x64.exe");

        try
        {
            if (steamExe is not null)
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = steamExe,
                    WorkingDirectory = Path.GetDirectoryName(steamExe) ?? options.GameRoot,
                    UseShellExecute = false
                };
                startInfo.ArgumentList.Add("-applaunch");
                startInfo.ArgumentList.Add(SteamAppId);
                foreach (var arg in args) startInfo.ArgumentList.Add(arg);
                Process.Start(startInfo);
                return "Launch command sent to Steam.";
            }

            if (File.Exists(dayzExe))
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = dayzExe,
                    WorkingDirectory = options.GameRoot,
                    UseShellExecute = false
                };
                foreach (var arg in args) startInfo.ArgumentList.Add(arg);
                Process.Start(startInfo);
                return "DayZ client launched directly.";
            }

            throw new InvalidOperationException("Could not find Steam or DayZ_x64.exe.");
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }
    }

    public string BuildLaunchPreview(LaunchOptions options)
    {
        var args = BuildGameArguments(options, includePassword: false);
        var executable = !string.IsNullOrWhiteSpace(options.SteamExe)
            ? $"{Quote(options.SteamExe)} -applaunch {SteamAppId}"
            : Quote(Path.Combine(options.GameRoot, "DayZ_x64.exe"));
        return executable + " " + string.Join(" ", args.Select(QuoteIfNeeded));
    }

    public void OpenOfficialLauncher(string gameRoot)
    {
        var launcher = Path.Combine(gameRoot, "DayZLauncher.exe");
        if (!File.Exists(launcher))
            throw new InvalidOperationException("Could not find DayZLauncher.exe.");

        Process.Start(new ProcessStartInfo
        {
            FileName = launcher,
            WorkingDirectory = gameRoot,
            UseShellExecute = true
        });
    }

    public void OpenWorkshop() =>
        Process.Start(new ProcessStartInfo
        {
            FileName = "https://steamcommunity.com/app/221100/workshop/",
            UseShellExecute = true
        });

    public void OpenGameFolder(string gameRoot)
    {
        if (Directory.Exists(gameRoot))
            Process.Start(new ProcessStartInfo { FileName = gameRoot, UseShellExecute = true });
    }

    private static List<string> BuildGameArguments(LaunchOptions options, bool includePassword)
    {
        var args = new List<string>();

        if (options.UseNoLauncher) args.Add("-nolauncher");

        if (!string.IsNullOrWhiteSpace(options.Nickname))
            args.Add($"-name={options.Nickname}");

        if (!string.IsNullOrWhiteSpace(options.ServerAddress))
        {
            args.Add($"-connect={options.ServerAddress}");
            args.Add($"-port={options.ServerPort}");
        }

        if (includePassword && !string.IsNullOrWhiteSpace(options.Password))
            args.Add($"-password={options.Password}");

        if (options.SelectedModPaths.Count > 0)
            args.Add("-mod=" + string.Join(";", options.SelectedModPaths));

        args.AddRange(SplitArguments(options.ExtraArgs));
        return args;
    }

    private static IEnumerable<string> SplitArguments(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) yield break;

        var current = new StringBuilder();
        var inQuotes = false;

        foreach (var ch in text)
        {
            if (ch == '"') { inQuotes = !inQuotes; continue; }
            if (char.IsWhiteSpace(ch) && !inQuotes)
            {
                if (current.Length > 0) { yield return current.ToString(); current.Clear(); }
                continue;
            }
            current.Append(ch);
        }

        if (current.Length > 0) yield return current.ToString();
    }

    private static string QuoteIfNeeded(string value) =>
        value.Contains(' ') || value.Contains(';') ? Quote(value) : value;

    private static string Quote(string value) =>
        "\"" + value.Replace("\"", "\\\"") + "\"";
}
