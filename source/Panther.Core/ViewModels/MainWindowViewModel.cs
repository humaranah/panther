using CommunityToolkit.Mvvm.ComponentModel;

namespace Panther.Core.ViewModels;

public partial class MainWindowViewModel(PlayerViewModel player, SettingsViewModel settings, LibraryViewModel library) : ViewModelBase
{
    private const string AppName = "Panther";

    public string WindowTitle { get; } = OperatingSystem.IsWindows() ? "" : AppName;
    public string ChromeTitle { get; } = OperatingSystem.IsWindows() ? AppName : "";

    /// <summary>The player shared by the player bar and the Now Playing page.</summary>
    public PlayerViewModel Player { get; } = player;

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = new NowPlayingViewModel(player);

    public void NavigateTo(string tag) => CurrentPage = tag switch
    {
        "now-playing" => new NowPlayingViewModel(Player),
        "library"     => library,
        "playlists"   => new PlaylistsViewModel(),
        "settings"    => settings,
        _             => CurrentPage
    };
}
