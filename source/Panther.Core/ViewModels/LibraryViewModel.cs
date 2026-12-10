using CommunityToolkit.Mvvm.ComponentModel;

namespace Panther.Core.ViewModels;

/// <summary>The Library page. It lives as long as the app, so the section and the lists are kept between visits.</summary>
public partial class LibraryViewModel(SongsViewModel songs) : ViewModelBase
{
    public SongsViewModel Songs { get; } = songs;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmptyMessage))]
    [NotifyPropertyChangedFor(nameof(IsSongsSelected))]
    private LibrarySection _selectedSection = LibrarySection.Songs;

    [ObservableProperty]
    private bool _isCompactLayout;

    public bool IsSongsSelected => SelectedSection == LibrarySection.Songs;

    public string EmptyMessage => SelectedSection switch
    {
        LibrarySection.Songs => "No songs in library",
        LibrarySection.Albums => "No albums in library",
        LibrarySection.Artists => "No artists in library",
        LibrarySection.Genres => "No genres in library",
        _ => string.Empty
    };
}
