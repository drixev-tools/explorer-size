using System.Text.Json;

namespace ExplorerSize.Core.Settings;

/// <summary>
/// Prefers a JSON file next to the application when writable; otherwise falls back to
/// <c>%LOCALAPPDATA%\ExplorerSize</c>.
/// </summary>
public sealed class PortableSettingsStore
{
    private const string FileName = "settings.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _appDirectory;
    private readonly string _fallbackDirectory;

    public PortableSettingsStore(string appDirectory, string? fallbackDirectory = null)
    {
        _appDirectory = appDirectory;
        _fallbackDirectory = fallbackDirectory
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ExplorerSize");
    }

    public string? ResolvedPath { get; private set; }

    public AppSettings Load()
    {
        foreach (var path in CandidatePaths())
        {
            try
            {
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                    if (settings is not null)
                    {
                        ResolvedPath = path;
                        return settings;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }

        return new AppSettings();
    }

    public bool Save(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);

        foreach (var path in CandidatePaths())
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(path, json);
                ResolvedPath = path;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        return false;
    }

    private IEnumerable<string> CandidatePaths()
    {
        yield return Path.Combine(_appDirectory, FileName);
        yield return Path.Combine(_fallbackDirectory, FileName);
    }
}
