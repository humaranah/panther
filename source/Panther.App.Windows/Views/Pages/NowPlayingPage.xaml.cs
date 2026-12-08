using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Panther.Core.ViewModels;

namespace Panther.App.Windows.Views.Pages;

public sealed partial class NowPlayingPage : Page
{
    public NowPlayingViewModel? ViewModel { get; private set; }

    public NowPlayingPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is NowPlayingViewModel viewModel)
        {
            ViewModel = viewModel;
            Bindings.Update();
        }
    }

    // A playback error replaces the artist/album line until the next track starts.
    private string GetSubtitle(string? errorMessage, string? subtitle) =>
        string.IsNullOrEmpty(errorMessage) ? subtitle ?? string.Empty : errorMessage;

    private async void OpenFile_Click(object sender, RoutedEventArgs e) =>
        await App.Current.MainWindow.PickAndPlayFileAsync();
}
