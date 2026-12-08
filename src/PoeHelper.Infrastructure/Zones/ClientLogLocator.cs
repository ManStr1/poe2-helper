using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PoeHelper.Infrastructure.Zones;

public static partial class ClientLogLocator
{
    public static string? FindPoe2(string? gameExe)
    {
        var candidates = new List<string>();
        if (gameExe != null && Path.GetDirectoryName(gameExe) is { } dir)
            candidates.Add(Path.Combine(dir, "logs", "Client.txt"));
        foreach (var library in SteamLibraries())
            candidates.Add(Path.Combine(library, "steamapps", "common", "Path of Exile 2", "logs", "Client.txt"));
        foreach (var root in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles })
            candidates.Add(Path.Combine(Environment.GetFolderPath(root), "Grinding Gear Games", "Path of Exile 2", "logs", "Client.txt"));
        return candidates.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
    }

    private static IEnumerable<string> SteamLibraries()
    {
        string? steam = null;
        try
        {
            steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        }
        catch (Exception)
        {
        }
        steam ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
        var libraries = new List<string> { steam.Replace('/', '\\') };
        var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        try
        {
            if (File.Exists(vdf))
                foreach (Match m in LibraryPath().Matches(File.ReadAllText(vdf)))
                    libraries.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
        }
        catch (IOException)
        {
        }
        return libraries.Distinct(StringComparer.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"""path""\s+""([^""]+)""")]
    private static partial Regex LibraryPath();
}
