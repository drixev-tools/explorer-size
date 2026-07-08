using System.Collections.ObjectModel;
using ExplorerSize.App.Mvvm;
using ExplorerSize.Core.Drives;
using ExplorerSize.Core.Models;
using ExplorerSize.Core.Scanning;
using ExplorerSize.Core.Settings;
using Microsoft.UI.Dispatching;

namespace ExplorerSize.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly ScanCoordinator _coordinator;
    private readonly PortableSettingsStore _settingsStore;
    private readonly AppSettings _settings;

    private CancellationTokenSource? _cts;
    private DriveItem? _selectedDrive;
    private string? _rootPath;
    private string? _selectedPath;
    private string _searchText = string.Empty;
    private bool _sortDescending = true;
    private bool _isScanning;
    private string _statusText = "Select a drive or folder, then Start analysis.";
    private string? _errorMessage;

    public MainViewModel(DispatcherQueue dispatcher)
    {
        _coordinator = new ScanCoordinator(new FolderScanService(), dispatcher);
        _settingsStore = new PortableSettingsStore(AppContext.BaseDirectory);
        _settings = _settingsStore.Load();

        _sortDescending = _settings.SortDescending;
        _coordinator.SortDescending = _sortDescending;
        _rootPath = _settings.LastRootPath;
        _selectedPath = _rootPath;

        Drives = new ObservableCollection<DriveItem>();
        RootNodes = new ObservableCollection<FolderNodeViewModel>();

        _coordinator.ReapplyRootHeat = ReapplyRootHeat;
        _coordinator.RemoveRootNode = vm =>
        {
            RootNodes.Remove(vm);
            ReapplyRootHeat();
        };
        _coordinator.OnStatusUpdate = msg => StatusText = msg;

        RefreshDrivesCommand = new RelayCommand(RefreshDrives);
        StartCommand = new AsyncRelayCommand(StartAnalysisAsync, () => CanStart);
        CancelCommand = new RelayCommand(Cancel, () => IsScanning);

        RefreshDrives();
    }

    public ScanCoordinator Coordinator => _coordinator;

    public ObservableCollection<DriveItem> Drives { get; }

    public ObservableCollection<FolderNodeViewModel> RootNodes { get; }

    public RelayCommand RefreshDrivesCommand { get; }

    public AsyncRelayCommand StartCommand { get; }

    public RelayCommand CancelCommand { get; }

    public DriveItem? SelectedDrive
    {
        get => _selectedDrive;
        set
        {
            if (SetProperty(ref _selectedDrive, value) && value is not null)
            {
                RootPath = value.RootPath;
            }
        }
    }

    public string? RootPath
    {
        get => _rootPath;
        set
        {
            if (SetProperty(ref _rootPath, value))
            {
                UpdateSelectedPathFromTree(null);
                OnPropertyChanged(nameof(CanStart));
                StartCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string? SelectedPath
    {
        get => _selectedPath;
        private set => SetProperty(ref _selectedPath, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _coordinator.SearchText = value ?? string.Empty;
                ApplySearch();
            }
        }
    }

    public bool SortDescending
    {
        get => _sortDescending;
        set
        {
            if (SetProperty(ref _sortDescending, value))
            {
                _coordinator.SortDescending = value;
                foreach (var root in RootNodes)
                {
                    root.ReapplySort();
                }

                PersistSettings();
            }
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                _coordinator.IsGlobalScanActive = value;
                OnPropertyChanged(nameof(CanStart));
                StartCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public bool CanStart => !IsScanning && !string.IsNullOrWhiteSpace(RootPath);

    public bool NoSearchResults =>
        !string.IsNullOrWhiteSpace(SearchText)
        && RootNodes.Count > 0
        && RootNodes.All(r => !r.IsVisible);

    public void UpdateSelectedPathFromTree(FolderNodeViewModel? node) =>
        SelectedPath = node?.FullPath ?? RootPath;

    public void SetRootFromFolder(string path)
    {
        SelectedDrive = null;
        RootPath = path;
        ErrorMessage = null;
    }

    public void RefreshDrives()
    {
        Drives.Clear();
        foreach (var drive in DriveEnumerator.GetDrives())
        {
            Drives.Add(drive);
        }
    }

    private async Task StartAnalysisAsync()
    {
        ErrorMessage = null;

        var root = RootPath;
        if (!DriveEnumerator.CanUseAsRoot(root))
        {
            ErrorMessage = $"The selected location cannot be read: {root}";
            StatusText = "Cannot start: root is inaccessible.";
            return;
        }

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        _coordinator.Token = _cts.Token;

        IsScanning = true;
        StatusText = $"Scanning {root}\u2026";
        RootNodes.Clear();

        var rootModel = new FolderNode(root!) { HasChildDirectories = true };
        var rootVm = new FolderNodeViewModel(rootModel, _coordinator);
        RootNodes.Add(rootVm);

        try
        {
            var sizeTask = _coordinator.Service.ComputeSizeAsync(root!, _cts.Token);
            await rootVm.EnsureChildrenLoadedAsync();

            try
            {
                var size = await sizeTask;
                rootVm.SetTotalSize(size.TotalBytes);
                if (!size.FullyAccessible)
                {
                    rootVm.MarkPartiallyInaccessible();
                }
            }
            catch (OperationCanceledException)
            {
            }

            rootVm.IsExpanded = true;
            ReapplyRootHeat();

            StatusText = _cts.IsCancellationRequested
                ? "Scan cancelled. Partial results shown."
                : $"Done. {rootVm.Children.Count(c => !c.IsPlaceholder)} top-level folders.";

            _settings.LastRootPath = root;
            PersistSettings();
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan cancelled. Partial results shown.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Scan failed: {ex.Message}";
            StatusText = "Scan failed.";
        }
        finally
        {
            IsScanning = false;
        }
    }

    private void Cancel()
    {
        _cts?.Cancel();
        StatusText = "Cancelling\u2026";
    }

    private void ApplySearch()
    {
        foreach (var root in RootNodes)
        {
            root.ApplySearch(_searchText);
        }

        OnPropertyChanged(nameof(NoSearchResults));
    }

    private void ReapplyRootHeat()
    {
        var roots = RootNodes.Where(r => !r.IsPlaceholder).ToList();
        if (roots.Count == 0)
        {
            return;
        }

        long max = roots.Max(r => r.TotalSize);
        foreach (var root in roots)
        {
            root.ApplyHeat(max);
        }
    }

    private void PersistSettings()
    {
        _settings.SortDescending = _sortDescending;
        _settingsStore.Save(_settings);
    }
}
