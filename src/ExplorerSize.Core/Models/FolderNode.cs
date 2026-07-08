namespace ExplorerSize.Core.Models;

public enum FolderLoadState
{
    NotLoaded,
    Loading,
    Loaded,
    Error
}

/// <summary>
/// Files are counted toward <see cref="TotalSize"/> but never shown as tree nodes.
/// </summary>
public sealed class FolderNode
{
    public FolderNode(string fullPath, string? name = null)
    {
        FullPath = fullPath;
        Name = name ?? DeriveName(fullPath);
    }

    public string Name { get; }

    public string FullPath { get; }

    public long TotalSize { get; set; }

    public bool IsAccessible { get; set; } = true;

    public bool HasChildDirectories { get; set; }

    public FolderLoadState LoadState { get; set; } = FolderLoadState.NotLoaded;

    private static string DeriveName(string fullPath)
    {
        var trimmed = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var leaf = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(leaf) ? fullPath : leaf;
    }
}
