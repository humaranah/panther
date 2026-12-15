using CommunityToolkit.Mvvm.ComponentModel;

namespace Panther.Core.ViewModels;

public partial class MainWindowViewModel(PlayerViewModel player, SettingsViewModel settings, LibraryViewModel library) : ViewModelBase
{
    private const string AppName = "Panther";

    public string WindowTitle { get; } = OperatingSystem.IsWindows() ? "" : AppName;
    public string ChromeTitle { get; } = OperatingSystem.IsWindows() ? AppName : "";

    /// <summary>The player shared by the player bar and the Now Playing page.</summary>
    public PlayerViewModel Player { get; } = player;

    private readonly Stack<string> _history = [];
    private string _currentTag = "now-playing";

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = new NowPlayingViewModel(player);

    /// <summary>True when there is a page to go back to.</summary>
    public bool CanGoBack => _history.Count > 0;

    public void NavigateTo(string tag)
    {
        if (PageFor(tag) is not { } page)
        {
            return;
        }

        // Going to the page that is already shown does not add a step to the history.
        if (tag != _currentTag)
        {
            _history.Push(_currentTag);
            _currentTag = tag;
            OnPropertyChanged(nameof(CanGoBack));
        }

        CurrentPage = page;
    }

    /// <summary>
    /// Goes back one step. The current page gets the first chance to go back inside itself (the Library closes
    /// its open album); otherwise the previous page of the history is shown.
    /// </summary>
    public void GoBack()
    {
        if (CurrentPage == library && library.TryGoBack())
        {
            return;
        }

        if (!_history.TryPop(out var tag))
        {
            return;
        }

        _currentTag = tag;
        CurrentPage = PageFor(tag)!;
        OnPropertyChanged(nameof(CanGoBack));
    }

    private ViewModelBase? PageFor(string tag) => tag switch
    {
        "now-playing" => new NowPlayingViewModel(Player),
        "library"     => library,
        "playlists"   => new PlaylistsViewModel(),
        "settings"    => settings,
        _             => null
    };
}
