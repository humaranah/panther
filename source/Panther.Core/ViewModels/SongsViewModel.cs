using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Panther.Core.Library;
using Panther.Core.Services;

namespace Panther.Core.ViewModels;

/// <summary>
/// The list of all the songs in the library. It lives as long as the app, so the list is kept when
/// the user browses other pages, and it is reloaded when a scan changes the library.
/// </summary>
public partial class SongsViewModel : ViewModelBase
{
    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private readonly ILibraryCatalog _catalog;
    private readonly PlayerViewModel _player;
    private readonly IUiDispatcher _dispatcher;

    private Dictionary<string, SongRow> _rowsByPath = new(PathComparer);
    private SongRow? _playingRow;
    private Task? _firstLoad;
    private bool _isLoaded;
    private int _loadCount;

    public SongsViewModel(ILibraryCatalog catalog, ILibraryScanner scanner, PlayerViewModel player, IUiDispatcher dispatcher)
    {
        _catalog = catalog;
        _player = player;
        _dispatcher = dispatcher;

        scanner.LibraryChanged += (_, _) => _dispatcher.Post(() => _ = LoadAsync());
        player.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PlayerViewModel.CurrentFilePath))
            {
                MarkPlayingRow();
            }
        };
    }

    /// <summary>The whole list is replaced when it is reloaded, which is faster than changing it row by row.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<SongRow> Songs { get; private set; } = [];

    /// <summary>True when the library has been read and has no songs.</summary>
    /// <summary>The same rows as <see cref="Songs"/>, under the letter they begin with.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<SongGroup> SongGroups { get; private set; } = [];

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>Loads the songs the first time it is called; later calls keep the list as it is.</summary>
    public Task EnsureLoadedAsync()
    {
        if (_isLoaded)
        {
            return Task.CompletedTask;
        }

        // Several views can ask at once; they share the one load in progress.
        return _firstLoad is { IsCompleted: false } loading ? loading : _firstLoad = LoadAsync();
    }

    public async Task LoadAsync()
    {
        // Only the latest load is shown, however the loads finish.
        var load = ++_loadCount;

        try
        {
            var songs = await _catalog.GetSongsAsync();

            if (load != _loadCount)
            {
                return;
            }

            SongRow[] rows = [.. songs.Select(song => new SongRow(song))];
            _rowsByPath = new Dictionary<string, SongRow>(PathComparer);

            foreach (var row in rows.Where(row => row.Song.Location.Source == TrackSourceKind.Local))
            {
                _rowsByPath[row.Song.Location.Uri] = row;
            }

            _playingRow = null;
            Songs = rows;
            SongGroups = Group(rows);
            _isLoaded = true;
            IsEmpty = rows.Length == 0;
            ErrorMessage = null;
            MarkPlayingRow();
        }
        catch (Exception ex) when (load == _loadCount)
        {
            ErrorMessage = $"The songs could not be loaded: {ex.Message}";
        }
        catch (Exception)
        {
            // A newer load has already replaced this one.
        }
    }

    private static SongGroup[] Group(SongRow[] rows) =>
    [
        .. rows
            .GroupBy(row => AlphabeticGroup.KeyOf(row.Song.SortKey))
            .OrderBy(group => group.Key, Comparer<string>.Create(AlphabeticGroup.Compare))
            .Select(group => new SongGroup(group.Key, [.. group])),
    ];

    [RelayCommand]
    private async Task PlayAsync(SongRow? row)
    {
        if (row?.Song.Location is { Source: TrackSourceKind.Local } location)
        {
            await _player.PlayFileAsync(location.Uri);
        }
    }

    private void MarkPlayingRow()
    {
        _rowsByPath.TryGetValue(_player.CurrentFilePath is { } path ? Path.GetFullPath(path) : string.Empty, out var row);

        if (row == _playingRow)
        {
            return;
        }

        _playingRow?.IsPlaying = false;
        row?.IsPlaying = true;
        _playingRow = row;
    }
}
