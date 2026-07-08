namespace ExplorerSize.Core.Deletion;

public interface IFolderDeletionService
{
    DeleteResult TryDelete(string path);
}
