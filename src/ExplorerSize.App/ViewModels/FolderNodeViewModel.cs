using System.Collections.ObjectModel;
using ExplorerSize.App.Mvvm;
using ExplorerSize.Core.Coloring;
using ExplorerSize.Core.Deletion;
using ExplorerSize.Core.Formatting;
using ExplorerSize.Core.Models;
using ExplorerSize.Core.Scanning;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace ExplorerSize.App.ViewModels;

public sealed class FolderNodeViewModel : ObservableObject
{
    private readonly ScanCoordinator _coordinator;
    private CancellationTokenSource? _refreshCts;
    private bool _isExpanded;
    private bool _isLoading;
    private bool _isVisible = true;
    private long _totalSize;
    private bool _isAccessible = true;
    private Brush? _background;
    private bool _childrenLoaded;
    private bool _loadInProgress;

    public FolderNodeViewModel(FolderNode model, ScanCoordinator coordinator, bool isPlaceholder = false)
    {
        Model = model;
        _coordinator = coordinator;
        IsPlaceholder = isPlaceholder;
        _totalSize = model.TotalSize;
        _isAccessible = model.IsAccessible;
        Children = new ObservableCollection<FolderNodeViewModel>();

        if (!isPlaceholder && model.HasChildDirectories)
        {
            Children.Add(CreatePlaceholder(coordinator));
        }

        OpenInExplorerCommand = new RelayCommand(OpenInExplorer, () => !IsPlaceholder);
        RefreshCommand = new AsyncRelayCommand(RefreshSubtreeAsync, () => CanRefreshOrDelete);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => CanRefreshOrDelete);
    }

    public FolderNode Model { get; }

    public FolderNodeViewModel? Parent { get; set; }

    public bool IsPlaceholder { get; }

    public string Name => Model.Name;

    public string FullPath => Model.FullPath;

    public ObservableCollection<FolderNodeViewModel> Children { get; }

    public RelayCommand OpenInExplorerCommand { get; }

    public AsyncRelayCommand RefreshCommand { get; }

    public AsyncRelayCommand DeleteCommand { get; }

    private bool CanRefreshOrDelete =>
        !IsPlaceholder && !(_coordinator.IsGlobalScanActive && IsLoading);

    public long TotalSize
    {
        get => _totalSize;
        private set
        {
            if (SetProperty(ref _totalSize, value))
            {
                OnPropertyChanged(nameof(SizeText));
            }
        }
    }

    public string SizeText => IsPlaceholder ? string.Empty : SizeFormatter.Format(TotalSize);

    public bool IsAccessible
    {
        get => _isAccessible;
        private set => SetProperty(ref _isAccessible, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                DeleteCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    public Brush? Background
    {
        get => _background;
        private set => SetProperty(ref _background, value);
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public Task EnsureChildrenLoadedAsync() =>
        EnsureChildrenLoadedAsync(_coordinator.Token, manageLoadingState: true);

    public async Task EnsureChildrenLoadedAsync(CancellationToken cancellationToken, bool manageLoadingState = true)
    {
        if (IsPlaceholder || _childrenLoaded || _loadInProgress)
        {
            return;
        }

        _loadInProgress = true;
        _childrenLoaded = true;
        if (manageLoadingState)
        {
            IsLoading = true;
        }
        Model.LoadState = FolderLoadState.Loading;

        try
        {
            var progress = new Progress<FolderNode>();
            var results = await _coordinator.Service
                .ScanChildFoldersAsync(FullPath, progress, cancellationToken)
                .ConfigureAwait(true);

            Children.Clear();

            long max = results.Count > 0 ? results.Max(r => r.TotalSize) : 0;
            var ordered = Order(results);

            foreach (var child in ordered)
            {
                var vm = new FolderNodeViewModel(child, _coordinator) { Parent = this };
                vm.ApplyHeat(max);
                Children.Add(vm);
            }

            Model.LoadState = FolderLoadState.Loaded;
            ApplySearch(_coordinator.SearchText);
        }
        catch (OperationCanceledException)
        {
            _childrenLoaded = false;
            Model.LoadState = FolderLoadState.NotLoaded;
        }
        catch
        {
            Model.LoadState = FolderLoadState.Error;
            IsAccessible = false;
        }
        finally
        {
            _loadInProgress = false;
            if (manageLoadingState)
            {
                IsLoading = false;
            }
        }
    }

    public async Task RefreshSubtreeAsync()
    {
        if (!CanRefreshOrDelete)
        {
            return;
        }

        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        _refreshCts = new CancellationTokenSource();
        var token = _refreshCts.Token;

        var previousSize = TotalSize;
        _childrenLoaded = false;
        IsLoading = true;
        Model.LoadState = FolderLoadState.Loading;

        Children.Clear();

        try
        {
            var sizeResult = await _coordinator.Service.ComputeSizeAsync(FullPath, token).ConfigureAwait(true);
            TotalSize = sizeResult.TotalBytes;
            IsAccessible = sizeResult.FullyAccessible;
            if (!sizeResult.FullyAccessible)
            {
                MarkPartiallyInaccessible();
            }

            var delta = SubtreeSizeHelper.ComputeSizeDelta(previousSize, TotalSize);
            Parent?.PropagateSizeChange(delta);

            _childrenLoaded = false;
            await EnsureChildrenLoadedAsync(token, manageLoadingState: false).ConfigureAwait(true);
            ReapplySiblingHeat();
            _coordinator.OnStatusUpdate?.Invoke($"Refreshed {FullPath}");
        }
        catch (OperationCanceledException)
        {
            _childrenLoaded = false;
            Model.LoadState = FolderLoadState.NotLoaded;
        }
        catch
        {
            Model.LoadState = FolderLoadState.Error;
            IsAccessible = false;
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void ReapplySort()
    {
        if (Children.Count == 0 || Children[0].IsPlaceholder)
        {
            return;
        }

        var ordered = _coordinator.SortDescending
            ? Children.OrderByDescending(c => c.TotalSize).ToList()
            : Children.OrderBy(c => c.TotalSize).ToList();

        Children.Clear();
        foreach (var c in ordered)
        {
            Children.Add(c);
            c.ReapplySort();
        }
    }

    /// <summary>
    /// Applies a case-insensitive name filter over loaded nodes. A node stays visible when it
    /// (or any loaded descendant) matches. Returns true when this node remains visible.
    /// </summary>
    public bool ApplySearch(string term)
    {
        bool selfMatches = string.IsNullOrWhiteSpace(term)
            || Name.Contains(term, StringComparison.OrdinalIgnoreCase);

        bool anyChildVisible = false;
        foreach (var child in Children)
        {
            if (child.IsPlaceholder)
            {
                continue;
            }

            if (child.ApplySearch(term))
            {
                anyChildVisible = true;
            }
        }

        IsVisible = selfMatches || anyChildVisible;
        return IsVisible;
    }

    public void SetTotalSize(long value) => TotalSize = value;

    public void MarkPartiallyInaccessible() => IsAccessible = false;

    public void ApplyHeat(long maxSiblingSize)
    {
        if (IsPlaceholder)
        {
            return;
        }

        var heat = HeatMap.ColorFor(TotalSize, maxSiblingSize);
        var color = Color.FromArgb(0x33, heat.R, heat.G, heat.B);
        Background = new SolidColorBrush(color);
    }

    public void ReapplySiblingHeat()
    {
        if (Parent is not null)
        {
            var siblings = Parent.Children.Where(c => !c.IsPlaceholder).ToList();
            if (siblings.Count == 0)
            {
                return;
            }

            long max = siblings.Max(s => s.TotalSize);
            foreach (var sibling in siblings)
            {
                sibling.ApplyHeat(max);
            }
        }
        else
        {
            _coordinator.ReapplyRootHeat?.Invoke();
        }
    }

    public void PropagateSizeChange(long delta)
    {
        if (delta == 0)
        {
            return;
        }

        TotalSize += delta;
        Parent?.PropagateSizeChange(delta);
    }

    private async Task DeleteAsync()
    {
        if (!CanRefreshOrDelete || _coordinator.ConfirmDeleteAsync is null)
        {
            return;
        }

        if (!await _coordinator.ConfirmDeleteAsync(FullPath).ConfigureAwait(true))
        {
            return;
        }

        var result = await Task.Run(() => _coordinator.DeletionService.TryDelete(FullPath)).ConfigureAwait(true);

        switch (result)
        {
            case DeleteResult.Success:
                RemoveFromTree();
                _coordinator.OnStatusUpdate?.Invoke($"Deleted {FullPath}");
                break;

            case DeleteResult.AccessDenied:
                if (_coordinator.ConfirmElevationAsync is not null
                    && await _coordinator.ConfirmElevationAsync().ConfigureAwait(true)
                    && ElevationHelper.TryRestartAsAdministrator())
                {
                    Application.Current.Exit();
                }
                break;

            case DeleteResult.NotFound:
                RemoveFromTree();
                _coordinator.OnStatusUpdate?.Invoke($"Folder no longer exists: {FullPath}");
                break;

            case DeleteResult.Error:
                _coordinator.OnStatusUpdate?.Invoke($"Could not delete {FullPath}");
                break;
        }
    }

    private void RemoveFromTree()
    {
        if (Parent is not null)
        {
            Parent.Children.Remove(this);
            Parent.ReapplySiblingHeat();
            var delta = SubtreeSizeHelper.ComputeSizeDelta(TotalSize, 0);
            Parent.PropagateSizeChange(delta);
        }
        else
        {
            _coordinator.RemoveRootNode?.Invoke(this);
        }
    }

    private IReadOnlyList<FolderNode> Order(IReadOnlyList<FolderNode> nodes) =>
        _coordinator.SortDescending
            ? nodes.OrderByDescending(n => n.TotalSize).ToList()
            : nodes.OrderBy(n => n.TotalSize).ToList();

    private void OpenInExplorer() => FileExplorerLauncher.OpenFolder(FullPath);

    private static FolderNodeViewModel CreatePlaceholder(ScanCoordinator coordinator) =>
        new(new FolderNode("__placeholder__", "Loading\u2026"), coordinator, isPlaceholder: true);
}
