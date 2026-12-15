using CommunityToolkit.Mvvm.ComponentModel;

namespace Panther.Core.ViewModels;

/// <summary>The Library page. It lives as long as the app, so the section and the lists are kept between visits.</summary>
public partial class LibraryViewModel(SongsViewModel songs, AlbumsViewModel albums) : ViewModelBase
{
    public SongsViewModel Songs { get; } = songs;

    public AlbumsViewModel Albums { get; } = albums;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmptyMessage))]
    [NotifyPropertyChangedFor(nameof(IsSongsSelected))]
    [NotifyPropertyChangedFor(nameof(IsAlbumsSelected))]
    [NotifyPropertyChangedFor(nameof(IsOtherSectionSelected))]
    private LibrarySection _selectedSection = LibrarySection.Songs;

    [ObservableProperty]
    private bool _isCompactLayout;

    public bool IsSongsSelected => SelectedSection == LibrarySection.Songs;

    public bool IsAlbumsSelected => SelectedSection == LibrarySection.Albums;

    /// <summary>True for the sections that are not implemented yet, which only show their empty message.</summary>
    public bool IsOtherSectionSelected => !IsSongsSelected && !IsAlbumsSelected;

    public string EmptyMessage => SelectedSection switch
    {
        LibrarySection.Songs => "No songs in library",
        LibrarySection.Albums => "No albums in library",
        LibrarySection.Artists => "No artists in library",
        LibrarySection.Genres => "No genres in library",
        _ => string.Empty
    };

    /// <summary>
    /// Goes back inside the page: closes the open album, if the Albums section is the one shown.
    /// Returns false when there is nothing to go back to, so the window goes to the previous page.
    /// </summary>
    public bool TryGoBack()
    {
        if (!IsAlbumsSelected || !Albums.IsAlbumOpen)
        {
            return false;
        }

        Albums.CloseCommand.Execute(null);
        return true;
    }
}
