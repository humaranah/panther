using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Panther.Core.Library;
using Panther.Core.Services;

namespace Panther.Core.ViewModels;

/// <summary>
/// The albums of the library, and the detail of the one the user opens. It lives as long as the app, so
/// the list and the open album are kept when the user browses other pages, and they are reloaded when a
/// scan changes the library.
/// </summary>
public partial class AlbumsViewModel : ViewModelBase
{
    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private readonly ILibraryCatalog _catalog;
    private readonly PlayerViewModel _player;
    private readonly IUiDispatcher _dispatcher;

    private Task? _firstLoad;
    private bool _isLoaded;
    private int _loadCount;
    private int _openCount;

    public AlbumsViewModel(ILibraryCatalog catalog, ILibraryScanner scanner, PlayerViewModel player, IUiDispatcher dispatcher)
    {
        _catalog = catalog;
        _player = player;
        _dispatcher = dispatcher;

        scanner.LibraryChanged += (_, _) => _dispatcher.Post(() => _ = RefreshAsync());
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
    public partial IReadOnlyList<AlbumRow> Albums { get; private set; } = [];

    /// <summary>True when the library has been read and has no albums.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    /// <summary>The open album, or null when the user is browsing the list.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAlbumOpen))]
    public partial AlbumDetail? SelectedAlbum { get; private set; }

    public bool IsAlbumOpen => SelectedAlbum is not null;

    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>Loads the albums the first time it is called; later calls keep the list as it is.</summary>
    public Task EnsureLoadedAsync()
    {
        if (_isLoaded)
        {
            return Task.CompletedTask;
        }

        // Several views can ask at once; they share the one load in progress.
        if (_firstLoad is { IsCompleted: true } loading)
        {
            return loading;
        }

        _firstLoad = LoadAsync();
        return _firstLoad;
    }

    public async Task LoadAsync()
    {
        // Only the latest load is shown, however the loads finish.
        var load = ++_loadCount;

        try
        {
            var albums = await _catalog.GetAlbumsAsync();

            if (load != _loadCount)
            {
                return;
            }

            AlbumRow[] rows = [.. albums.Select(album => new AlbumRow(album))];
            Albums = rows;
            _isLoaded = true;
            IsEmpty = rows.Length == 0;
            ErrorMessage = null;
        }
        catch (Exception ex) when (load == _loadCount)
        {
            ErrorMessage = $"The albums could not be loaded: {ex.Message}";
        }
        catch (Exception)
        {
            // A newer load has already replaced this one.
        }
    }

    // Concurrent calls are allowed so the last album asked for wins, however the loads finish.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task OpenAsync(AlbumRow? row)
    {
        if (row is null)
        {
            return;
        }

        var open = ++_openCount;

        try
        {
            var songs = await _catalog.GetSongsAsync(new SongFilter(AlbumId: row.Album.Id));

            if (open != _openCount)
            {
                return;
            }

            SelectedAlbum = new AlbumDetail(row.Album, [.. songs.Select(song => new SongRow(song))]);
            ErrorMessage = null;
            MarkPlayingRow();
        }
        catch (Exception ex) when (open == _openCount)
        {
            ErrorMessage = $"The album could not be opened: {ex.Message}";
        }
        catch (Exception)
        {
            // Another album has been asked for, or the user went back to the list.
        }
    }

    [RelayCommand]
    private void Close()
    {
        // An album that is still loading is not shown once it arrives.
        _openCount++;
        SelectedAlbum = null;
    }

    [RelayCommand]
    private async Task PlayAsync(SongRow? row)
    {
        if (row?.Song.Location is { Source: TrackSourceKind.Local } location)
        {
            await _player.PlayFileAsync(location.Uri);
        }
    }

    private async Task RefreshAsync()
    {
        var openId = SelectedAlbum?.Album.Id;
        await LoadAsync();

        if (openId is not { } id)
        {
            return;
        }

        if (Albums.FirstOrDefault(row => row.Album.Id == id) is { } row)
        {
            await OpenAsync(row);
        }
        else
        {
            Close();
        }
    }

    private void MarkPlayingRow()
    {
        if (SelectedAlbum is not { } album)
        {
            return;
        }

        var path = _player.CurrentFilePath is { } current ? Path.GetFullPath(current) : null;

        foreach (var row in album.Songs)
        {
            row.IsPlaying = path is not null
                && row.Song.Location.Source == TrackSourceKind.Local
                && PathComparer.Equals(row.Song.Location.Uri, path);
        }
    }
}
