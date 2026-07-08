using ExplorerSize.Core.Scanning;

namespace ExplorerSize.Core.Tests;

public class DirectorySizeTests
{
    [Fact]
    public void ComputesSizeAcrossNestedFolders()
    {
        using var temp = new TempDir();
        temp.CreateFile("a.bin", 1000);
        temp.CreateFile("sub1/b.bin", 2000);
        temp.CreateFile("sub1/sub2/c.bin", 3000);

        var result = new DirectoryScanner().ComputeDirectorySize(temp.Path);

        Assert.Equal(6000, result.TotalBytes);
        Assert.True(result.FullyAccessible);
    }

    [Fact]
    public void EmptyFolderHasZeroSize()
    {
        using var temp = new TempDir();
        temp.CreateSubDir("emptychild");

        var result = new DirectoryScanner().ComputeDirectorySize(temp.Path);

        Assert.Equal(0, result.TotalBytes);
    }

    [Fact]
    public void FilesAreCountedTowardTotalsButFoldersEnumerateChildrenOnly()
    {
        using var temp = new TempDir();
        temp.CreateFile("root.bin", 500);
        temp.CreateSubDir("childA");
        temp.CreateSubDir("childB");
        temp.CreateFile("childA/inner.bin", 100);

        var scanner = new DirectoryScanner();

        var children = scanner.EnumerateChildDirectories(temp.Path).ToList();
        Assert.Equal(2, children.Count);

        var total = scanner.ComputeDirectorySize(temp.Path);
        Assert.Equal(600, total.TotalBytes);
    }
}
