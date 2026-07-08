using System.Collections.Concurrent;
using ExplorerSize.Core.Models;

namespace ExplorerSize.Core.Scanning;

/// <summary>
/// Async, cancellable scanning engine. Reports each completed folder through
/// <see cref="IProgress{T}"/> and preserves partial results when cancelled.
/// </summary>
public sealed class FolderScanService
{
    private readonly IDirectoryScanner _scanner;
    private readonly int _maxDegreeOfParallelism;

    public FolderScanService(IDirectoryScanner? scanner = null, int? maxDegreeOfParallelism = null)
    {
        _scanner = scanner ?? new DirectoryScanner();
        _maxDegreeOfParallelism = maxDegreeOfParallelism ?? Math.Clamp(Environment.ProcessorCount / 2, 2, 8);
    }

    public async Task<IReadOnlyList<FolderNode>> ScanChildFoldersAsync(
        string parentPath,
        IProgress<FolderNode>? progress = null,
        CancellationToken cancellationToken = default)
    {
        List<string> childPaths;
        try
        {
            childPaths = await Task
                .Run(() => _scanner.EnumerateChildDirectories(parentPath).ToList(), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return Array.Empty<FolderNode>();
        }

        var results = new ConcurrentBag<FolderNode>();
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = _maxDegreeOfParallelism,
            CancellationToken = cancellationToken,
        };

        try
        {
            await Parallel.ForEachAsync(childPaths, options, (childPath, ct) =>
            {
                var size = _scanner.ComputeDirectorySize(childPath, ct);
                var node = new FolderNode(childPath)
                {
                    TotalSize = size.TotalBytes,
                    IsAccessible = size.FullyAccessible,
                    HasChildDirectories = _scanner.EnumerateChildDirectories(childPath).Any(),
                    LoadState = FolderLoadState.NotLoaded,
                };

                results.Add(node);
                progress?.Report(node);
                return ValueTask.CompletedTask;
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }

        return results.ToArray();
    }

    public Task<SizeResult> ComputeSizeAsync(string path, CancellationToken cancellationToken = default) =>
        Task.Run(() => _scanner.ComputeDirectorySize(path, cancellationToken), cancellationToken);
}
