namespace ExplorerSize.Core.Scanning;

/// <summary>Kept as an interface so the scanning engine can be unit-tested with fakes.</summary>
public interface IDirectoryScanner
{
    /// <summary>Excludes symlinks, junctions, and other reparse points.</summary>
    IEnumerable<string> EnumerateChildDirectories(string path);

    /// <summary>Skips unreadable items without failing the overall computation.</summary>
    SizeResult ComputeDirectorySize(string path, CancellationToken cancellationToken = default);
}
