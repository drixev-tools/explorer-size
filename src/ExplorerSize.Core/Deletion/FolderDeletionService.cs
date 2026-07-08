namespace ExplorerSize.Core.Deletion;

public sealed class FolderDeletionService : IFolderDeletionService
{
    private readonly Func<string, bool> _exists;
    private readonly Action<string> _delete;

    public FolderDeletionService()
        : this(path => Directory.Exists(path), path => Directory.Delete(path, recursive: true))
    {
    }

    internal FolderDeletionService(Func<string, bool> exists, Action<string> delete)
    {
        _exists = exists;
        _delete = delete;
    }

    public DeleteResult TryDelete(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return DeleteResult.NotFound;
        }

        if (!_exists(path))
        {
            return DeleteResult.NotFound;
        }

        try
        {
            _delete(path);
            return DeleteResult.Success;
        }
        catch (UnauthorizedAccessException)
        {
            return DeleteResult.AccessDenied;
        }
        catch (DirectoryNotFoundException)
        {
            return DeleteResult.NotFound;
        }
        catch (IOException)
        {
            return DeleteResult.Error;
        }
        catch (Exception)
        {
            return DeleteResult.Error;
        }
    }
}
