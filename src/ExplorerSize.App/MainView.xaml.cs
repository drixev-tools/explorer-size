using ExplorerSize.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace ExplorerSize.App;

public sealed partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        ViewModel = new MainViewModel(DispatcherQueue);
        Loaded += OnLoaded;
    }

    public MainViewModel ViewModel { get; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.Coordinator.ConfirmDeleteAsync = path =>
            FolderActionDialogs.ConfirmDeleteAsync(XamlRoot, path);
        ViewModel.Coordinator.ConfirmElevationAsync = () =>
            FolderActionDialogs.ConfirmElevationAsync(XamlRoot);
    }

    private async void Tree_Expanding(TreeView sender, TreeViewExpandingEventArgs args)
    {
        if (args.Item is FolderNodeViewModel node)
        {
            await node.EnsureChildrenLoadedAsync();
        }
    }

    private void Tree_SelectionChanged(object sender, TreeViewSelectionChangedEventArgs e)
    {
        ViewModel.UpdateSelectedPathFromTree(Tree.SelectedItem as FolderNodeViewModel);
    }

    private async void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker
        {
            SuggestedStartLocation = PickerLocationId.ComputerFolder,
        };
        picker.FileTypeFilter.Add("*");

        var window = App.MainWindow;
        if (window is not null)
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        }

        var folder = await picker.PickSingleFolderAsync();
        if (folder is not null)
        {
            ViewModel.SetRootFromFolder(folder.Path);
        }
    }
}
