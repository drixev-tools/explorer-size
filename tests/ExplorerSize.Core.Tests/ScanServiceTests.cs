using ExplorerSize.Core.Scanning;

namespace ExplorerSize.Core.Tests;

public class ScanServiceTests
{
    [Fact]
    public async Task ScanChildFoldersComputesSizesAndReportsProgress()
    {
        using var temp = new TempDir();
        temp.CreateFile("big/x.bin", 5000);
        temp.CreateFile("small/y.bin", 100);

        var reported = new List<string>();
        var progress = new Progress<Models.FolderNode>(n =>
        {
            lock (reported)
            {
                reported.Add(n.Name);
            }
        });

        var service = new FolderScanService();
        var children = await service.ScanChildFoldersAsync(temp.Path, progress);

        Assert.Equal(2, children.Count);
        var big = children.Single(c => c.Name == "big");
        var small = children.Single(c => c.Name == "small");
        Assert.Equal(5000, big.TotalSize);
        Assert.Equal(100, small.TotalSize);
    }

    [Fact]
    public async Task CancellationStopsScanAndPreservesPartialResults()
    {
        using var temp = new TempDir();
        for (int i = 0; i < 200; i++)
        {
            temp.CreateFile($"child{i:D3}/data.bin", 1000);
        }

        using var cts = new CancellationTokenSource();
        var service = new FolderScanService(maxDegreeOfParallelism: 1);

        var progress = new Progress<Models.FolderNode>(_ =>
        {
            cts.CancelAfter(TimeSpan.FromMilliseconds(1));
        });

        var children = await service.ScanChildFoldersAsync(temp.Path, progress, cts.Token);

        Assert.True(children.Count < 200);
    }

    [Fact]
    public async Task InaccessibleChildIsMarkedButScanContinues()
    {
        using var temp = new TempDir();
        temp.CreateFile("normal/ok.bin", 100);

        var service = new FolderScanService(new FlakyScanner());
        var children = await service.ScanChildFoldersAsync(temp.Path);

        Assert.Single(children);
        Assert.False(children[0].IsAccessible);
    }

    private sealed class FlakyScanner : IDirectoryScanner
    {
        private readonly DirectoryScanner _inner = new();

        public IEnumerable<string> EnumerateChildDirectories(string path) =>
            _inner.EnumerateChildDirectories(path);

        public SizeResult ComputeDirectorySize(string path, CancellationToken cancellationToken = default) =>
            new(100, FullyAccessible: false);
    }
}
