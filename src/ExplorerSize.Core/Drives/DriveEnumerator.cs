namespace ExplorerSize.Core.Drives;

public static class DriveEnumerator
{
    public static IReadOnlyList<DriveItem> GetDrives()
    {
        var items = new List<DriveItem>();

        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                var ready = drive.IsReady;
                var label = ready && !string.IsNullOrWhiteSpace(drive.VolumeLabel)
                    ? $"{drive.VolumeLabel} ({drive.Name.TrimEnd('\\')})"
                    : drive.Name.TrimEnd('\\');

                items.Add(new DriveItem
                {
                    RootPath = drive.RootDirectory.FullName,
                    Label = label,
                    DriveType = drive.DriveType.ToString(),
                    TotalCapacity = ready ? drive.TotalSize : 0,
                    FreeSpace = ready ? drive.AvailableFreeSpace : 0,
                    IsReady = ready,
                });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
            }
        }

        return items;
    }

    public static bool CanUseAsRoot(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            if (!Directory.Exists(path))
            {
                return false;
            }

            using var enumerator = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
            enumerator.MoveNext();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }
}
