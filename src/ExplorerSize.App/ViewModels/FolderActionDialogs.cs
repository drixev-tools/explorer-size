using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ExplorerSize.App.ViewModels;

public static class FolderActionDialogs
{
    public static async Task<bool> ConfirmDeleteAsync(XamlRoot xamlRoot, string path)
    {
        var dialog = new ContentDialog
        {
            Title = "Delete folder?",
            Content = $"Delete \"{path}\" and all its contents? This cannot be undone.",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = xamlRoot,
        };

        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    public static async Task<bool> ConfirmElevationAsync(XamlRoot xamlRoot)
    {
        var dialog = new ContentDialog
        {
            Title = "Administrator permission required",
            Content = "Explorer Size needs administrator permission to delete this folder. Restart as administrator?",
            PrimaryButtonText = "Restart as administrator",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = xamlRoot,
        };

        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}
