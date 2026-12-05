using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage;
using Windows.Storage.FileProperties;
using ZoomIN.App.Games;
using ZoomIN.App.Localization;
using ZoomIN.App.ViewModels;
using ZoomIN.Core.Games;

namespace ZoomIN.App.Views.Pages;

public sealed partial class GamesPage : Page
{
    public GamesPage()
    {
        InitializeComponent();
    }

    public GamesViewModel? Vm { get; private set; }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        var services = (PageServices)e.Parameter;
        try
        {
            Vm = services.Create<GamesViewModel>();
            Bindings.Update();
            foreach (var row in Vm.Games)
            {
                await LoadIconAsync(row);
            }
        }
        catch (Exception ex)
        {
            // An async void override must not let an error reach the app's crash handler.
            services.Get<ILogger<GamesPage>>().PageFailed(ex);
            PageError.Text = Text.Get("Games.PageFailed");
            PageError.Visibility = Visibility.Visible;
        }
    }

    // The game's own icon, read from its installed program: ZoomIN never ships it (copyright).
    // Optional: whatever goes wrong, the glyph stays.
    private static async Task LoadIconAsync(GameRow row)
    {
        if (row.ExePath is not { } exe)
        {
            return;
        }

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(exe);
            using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 64);
            if (thumbnail is null)
            {
                return;
            }

            var image = new BitmapImage();
            await image.SetSourceAsync(thumbnail);
            row.Icon = image;
        }
        catch (Exception)
        {
            // Keep the glyph.
        }
    }

    private async void OnInstall(object sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm || sender is not FrameworkElement { Tag: GameRow row })
        {
            return;
        }

        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = Text.Format("Games.Warn.Title", row.Name),
                Content = new ScrollViewer
                {
                    Content = new TextBlock { Text = Text.Format("Games.Warn.Text", row.Name, MelonLoaderRelease.Version), TextWrapping = TextWrapping.Wrap },
                },
                PrimaryButtonText = Text.Get("Games.Warn.Confirm"),
                CloseButtonText = Text.Get("Games.Warn.Cancel"),
                DefaultButton = ContentDialogButton.Close,
            };

            // Nothing is written unless the user agrees (ADR-0034).
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await vm.InstallAsync(row);
            }
            else
            {
                vm.Declined(row);
            }
        }
        catch (Exception ex)
        {
            // An async void handler must not let an error reach the app's crash handler.
            vm.Failed(row, "install", ex);
        }
    }

    // A newer mod over an installed one: the user agreed to the adaptation when installing it.
    private async void OnUpdate(object sender, RoutedEventArgs e)
    {
        if (Vm is { } vm && sender is FrameworkElement { Tag: GameRow row })
        {
            try
            {
                await vm.InstallAsync(row);
            }
            catch (Exception ex)
            {
                vm.Failed(row, "update", ex);
            }
        }
    }

    private async void OnUninstall(object sender, RoutedEventArgs e)
    {
        if (Vm is { } vm && sender is FrameworkElement { Tag: GameRow row })
        {
            try
            {
                await vm.UninstallAsync(row);
            }
            catch (Exception ex)
            {
                vm.Failed(row, "uninstall", ex);
            }
        }
    }
}
