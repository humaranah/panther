using CommunityToolkit.Mvvm.ComponentModel;

namespace Panther.Core.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private const string AppName = "Panther";

    public string WindowTitle { get; } = OperatingSystem.IsWindows() ? "" : AppName;
    public string ChromeTitle { get; } = OperatingSystem.IsWindows() ? AppName : "";

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = new NowPlayingViewModel();

    public void NavigateTo(string tag) => CurrentPage = tag switch
    {
        "now-playing" => new NowPlayingViewModel(),
        "library"     => new LibraryViewModel(),
        "playlists"   => new PlaylistsViewModel(),
        "settings"    => new SettingsViewModel(),
        _             => CurrentPage
    };
}
