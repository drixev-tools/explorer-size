using ExplorerSize.Core.Deletion;
using ExplorerSize.Core.Scanning;
using Microsoft.UI.Dispatching;

namespace ExplorerSize.App.ViewModels;

public sealed class ScanCoordinator
{
    public ScanCoordinator(FolderScanService service, DispatcherQueue dispatcher)
    {
        Service = service;
        Dispatcher = dispatcher;
        DeletionService = new FolderDeletionService();
    }

    public FolderScanService Service { get; }

    public DispatcherQueue Dispatcher { get; }

    public IFolderDeletionService DeletionService { get; }

    public CancellationToken Token { get; set; } = CancellationToken.None;

    public bool SortDescending { get; set; } = true;

    public string SearchText { get; set; } = string.Empty;

    public bool IsGlobalScanActive { get; set; }

    public Func<string, Task<bool>>? ConfirmDeleteAsync { get; set; }

    public Func<Task<bool>>? ConfirmElevationAsync { get; set; }

    public Action<string>? OnStatusUpdate { get; set; }

    public Action? ReapplyRootHeat { get; set; }

    public Action<FolderNodeViewModel>? RemoveRootNode { get; set; }
}
