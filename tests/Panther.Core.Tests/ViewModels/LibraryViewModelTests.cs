using Moq;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Library;
using Panther.Core.Services;
using Panther.Core.Tests.Fakes;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class LibraryViewModelTests
{
    private static PlayerViewModel CreatePlayer() =>
        new(Mock.Of<IAudioPlayer>(), Mock.Of<ITrackMetadataReader>(), new ImmediateDispatcher());

    private static SongsViewModel CreateSongs() =>
        new(Mock.Of<ILibraryCatalog>(), Mock.Of<ILibraryScanner>(), CreatePlayer(), new ImmediateDispatcher());

    private static AlbumsViewModel CreateAlbums() =>
        new(Mock.Of<ILibraryCatalog>(), Mock.Of<ILibraryScanner>(), CreatePlayer(), new ImmediateDispatcher());

    private static LibraryViewModel CreateSut() => new(CreateSongs(), CreateAlbums());

    [Fact]
    public void Songs_IsTheViewModelGiven()
    {
        var songs = CreateSongs();

        var sut = new LibraryViewModel(songs, CreateAlbums());

        Assert.Same(songs, sut.Songs);
    }

    [Fact]
    public void Albums_IsTheViewModelGiven()
    {
        var albums = CreateAlbums();

        var sut = new LibraryViewModel(CreateSongs(), albums);

        Assert.Same(albums, sut.Albums);
    }

    [Theory]
    [InlineData(LibrarySection.Songs, false)]
    [InlineData(LibrarySection.Albums, false)]
    [InlineData(LibrarySection.Artists, true)]
    [InlineData(LibrarySection.Genres, true)]
    public void IsOtherSectionSelected_IsTrueOnlyForSectionsWithoutView(LibrarySection section, bool expected)
    {
        var sut = CreateSut();

        sut.SelectedSection = section;

        Assert.Equal(expected, sut.IsOtherSectionSelected);
    }

    [Theory]
    [InlineData(LibrarySection.Songs, false)]
    [InlineData(LibrarySection.Albums, true)]
    [InlineData(LibrarySection.Artists, false)]
    public void IsAlbumsSelected_ReflectsSelectedSection(LibrarySection section, bool expected)
    {
        var sut = CreateSut();

        sut.SelectedSection = section;

        Assert.Equal(expected, sut.IsAlbumsSelected);
    }

    [Fact]
    public void SelectedSection_DefaultsToSongs()
    {
        var sut = CreateSut();

        Assert.Equal(LibrarySection.Songs, sut.SelectedSection);
        Assert.Equal("No songs in library", sut.EmptyMessage);
    }

    [Theory]
    [InlineData(LibrarySection.Songs, "No songs in library")]
    [InlineData(LibrarySection.Albums, "No albums in library")]
    [InlineData(LibrarySection.Artists, "No artists in library")]
    [InlineData(LibrarySection.Genres, "No genres in library")]
    public void EmptyMessage_ReflectsSelectedSection(LibrarySection section, string expectedMessage)
    {
        var sut = CreateSut();
        sut.SelectedSection = section;

        Assert.Equal(expectedMessage, sut.EmptyMessage);
    }

    [Fact]
    public void EmptyMessage_ForUndefinedSection_IsEmpty()
    {
        var sut = CreateSut();
        sut.SelectedSection = (LibrarySection)(-1);

        Assert.Equal(string.Empty, sut.EmptyMessage);
    }

    [Fact]
    public void SettingSelectedSection_RaisesPropertyChangedForItselfAndEmptyMessage()
    {
        var sut = CreateSut();
        var raisedProperties = new List<string?>();
        sut.PropertyChanged += (_, e) => raisedProperties.Add(e.PropertyName);

        sut.SelectedSection = LibrarySection.Albums;

        Assert.Contains(nameof(LibraryViewModel.SelectedSection), raisedProperties);
        Assert.Contains(nameof(LibraryViewModel.EmptyMessage), raisedProperties);
    }

    [Theory]
    [InlineData(LibrarySection.Songs, true)]
    [InlineData(LibrarySection.Albums, false)]
    [InlineData(LibrarySection.Genres, false)]
    public void IsSongsSelected_IsTrueOnlyForTheSongsSection(LibrarySection section, bool expected)
    {
        var sut = CreateSut();

        sut.SelectedSection = section;

        Assert.Equal(expected, sut.IsSongsSelected);
    }

    [Fact]
    public void SettingSelectedSection_RaisesPropertyChangedForIsSongsSelected()
    {
        var sut = CreateSut();
        var raised = new List<string?>();
        sut.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        sut.SelectedSection = LibrarySection.Artists;

        Assert.Contains(nameof(LibraryViewModel.IsSongsSelected), raised);
    }

    [Fact]
    public void SettingSelectedSection_ToSameValue_DoesNotRaisePropertyChanged()
    {
        var sut = CreateSut();
        var raised = false;
        sut.PropertyChanged += (_, _) => raised = true;

        sut.SelectedSection = LibrarySection.Songs;

        Assert.False(raised);
    }

    [Fact]
    public void SettingIsCompactLayout_DoesNotAffectEmptyMessage()
    {
        var sut = CreateSut();
        var raisedProperties = new List<string?>();
        sut.PropertyChanged += (_, e) => raisedProperties.Add(e.PropertyName);

        sut.IsCompactLayout = true;

        Assert.Contains(nameof(LibraryViewModel.IsCompactLayout), raisedProperties);
        Assert.DoesNotContain(nameof(LibraryViewModel.EmptyMessage), raisedProperties);
    }

    private static async Task<LibraryViewModel> CreateSutWithAnOpenAlbumAsync()
    {
        var album = new AlbumItem(1, "Black Fur", null, null, 0, null);
        var catalog = new Mock<ILibraryCatalog>();
        catalog.Setup(c => c.GetSongsAsync(It.IsAny<SongFilter?>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var albums = new AlbumsViewModel(catalog.Object, Mock.Of<ILibraryScanner>(), CreatePlayer(), new ImmediateDispatcher());
        await albums.OpenCommand.ExecuteAsync(new AlbumRow(album));

        return new LibraryViewModel(CreateSongs(), albums) { SelectedSection = LibrarySection.Albums };
    }

    [Fact]
    public async Task TryGoBack_WithAnOpenAlbumInTheAlbumsSection_ClosesItAndReturnsTrue()
    {
        var sut = await CreateSutWithAnOpenAlbumAsync();

        var handled = sut.TryGoBack();

        Assert.True(handled);
        Assert.Null(sut.Albums.SelectedAlbum);
    }

    [Fact]
    public async Task TryGoBack_AfterClosingTheAlbum_ReturnsFalse()
    {
        var sut = await CreateSutWithAnOpenAlbumAsync();
        sut.TryGoBack();

        Assert.False(sut.TryGoBack());
    }

    [Fact]
    public void TryGoBack_WithoutAnOpenAlbum_ReturnsFalse()
    {
        var sut = CreateSut();
        sut.SelectedSection = LibrarySection.Albums;

        Assert.False(sut.TryGoBack());
    }

    [Fact]
    public async Task TryGoBack_WithAnOpenAlbumButAnotherSectionShown_ReturnsFalseAndKeepsTheAlbum()
    {
        var sut = await CreateSutWithAnOpenAlbumAsync();
        sut.SelectedSection = LibrarySection.Songs;

        var handled = sut.TryGoBack();

        Assert.False(handled);
        Assert.NotNull(sut.Albums.SelectedAlbum);
    }
}
