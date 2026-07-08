using ExplorerSize.Core.Deletion;

namespace ExplorerSize.Core.Tests;

public class FolderDeletionServiceTests
{
    [Fact]
    public void TryDelete_RemovesFolder_OnSuccess()
    {
        using var temp = new TempDir();
        var target = temp.CreateSubDir("to-delete");
        temp.CreateFile("to-delete/file.bin", 10);

        var service = new FolderDeletionService();
        var result = service.TryDelete(target);

        Assert.Equal(DeleteResult.Success, result);
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public void TryDelete_ReturnsNotFound_WhenMissing()
    {
        var service = new FolderDeletionService();
        var result = service.TryDelete(@"C:\nonexistent\ExplorerSizeTest_" + Guid.NewGuid().ToString("N"));

        Assert.Equal(DeleteResult.NotFound, result);
    }

    [Fact]
    public void TryDelete_MapsUnauthorizedAccess_ToAccessDenied()
    {
        var service = new FolderDeletionService(
            _ => true,
            _ => throw new UnauthorizedAccessException("denied"));
        var result = service.TryDelete(@"C:\any");

        Assert.Equal(DeleteResult.AccessDenied, result);
    }

    [Fact]
    public void TryDelete_MapsIOException_ToError()
    {
        var service = new FolderDeletionService(
            _ => true,
            _ => throw new IOException("locked"));
        var result = service.TryDelete(@"C:\any");

        Assert.Equal(DeleteResult.Error, result);
    }
}
