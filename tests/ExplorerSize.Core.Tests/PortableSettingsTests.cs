using ExplorerSize.Core.Settings;

namespace ExplorerSize.Core.Tests;

public class PortableSettingsTests
{
    [Fact]
    public void SavesAndLoadsNextToApplication()
    {
        using var temp = new TempDir();
        var store = new PortableSettingsStore(temp.Path, fallbackDirectory: temp.CreateSubDir("fallback"));

        store.Save(new AppSettings { LastRootPath = @"C:\Data", SortDescending = false });
        var loaded = store.Load();

        Assert.Equal(@"C:\Data", loaded.LastRootPath);
        Assert.False(loaded.SortDescending);
        Assert.Equal(Path.Combine(temp.Path, "settings.json"), store.ResolvedPath);
    }

    [Fact]
    public void ReturnsDefaultsWhenNoFileExists()
    {
        using var temp = new TempDir();
        var store = new PortableSettingsStore(temp.Path, fallbackDirectory: temp.CreateSubDir("fallback"));

        var loaded = store.Load();

        Assert.Null(loaded.LastRootPath);
        Assert.True(loaded.SortDescending);
    }
}
