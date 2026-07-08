using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Windows.UI;

namespace ExplorerSize.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = "Explorer Size";
        CustomizeTitleBar();
        ResizeToPreferredSize();
        Activated += OnActivated;
    }

    private void ResizeToPreferredSize()
    {
        try
        {
            var displayArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            var work = displayArea.WorkArea;

            int width = work.Width / 3;
            int height = work.Height / 2;

            AppWindow.Resize(new SizeInt32(width, height));

            int x = work.X + (work.Width - width) / 2;
            int y = work.Y + (work.Height - height) / 2;
            AppWindow.Move(new PointInt32(x, y));
        }
        catch
        {
        }
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        Activated -= OnActivated;
        SetWindowIcon();
    }

    private void CustomizeTitleBar()
    {
        try
        {
            var titleBar = AppWindow.TitleBar;

            var background = Color.FromArgb(0xFF, 0x20, 0x20, 0x20);
            var hover = Color.FromArgb(0xFF, 0x2E, 0x2E, 0x2E);
            var pressed = Color.FromArgb(0xFF, 0x3A, 0x3A, 0x3A);
            var foreground = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
            var inactiveForeground = Color.FromArgb(0xFF, 0x9A, 0x9A, 0x9A);

            titleBar.BackgroundColor = background;
            titleBar.InactiveBackgroundColor = background;
            titleBar.ForegroundColor = foreground;
            titleBar.InactiveForegroundColor = inactiveForeground;

            titleBar.ButtonBackgroundColor = background;
            titleBar.ButtonInactiveBackgroundColor = background;
            titleBar.ButtonForegroundColor = foreground;
            titleBar.ButtonInactiveForegroundColor = inactiveForeground;
            titleBar.ButtonHoverBackgroundColor = hover;
            titleBar.ButtonHoverForegroundColor = foreground;
            titleBar.ButtonPressedBackgroundColor = pressed;
            titleBar.ButtonPressedForegroundColor = foreground;
        }
        catch
        {
        }
    }

    private void SetWindowIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (!File.Exists(iconPath))
            {
                return;
            }

            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            var appWindow = AppWindow.GetFromWindowId(windowId);
            appWindow.SetIcon(iconPath);
        }
        catch
        {
        }
    }
}
