using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Panther.App.Windows.Views.Pages;

public sealed partial class NowPlayingPage : Page
{
    public NowPlayingPage() => InitializeComponent();

    private async void OpenFile_Click(object sender, RoutedEventArgs e) =>
        await App.Current.MainWindow.PickAndPlayFileAsync();
}
