using Moq;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Library;
using Panther.Core.Services;
using Panther.Core.Tests.Fakes;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class LibraryViewModelTests
{
    private static LibraryViewModel CreateSut() => new(new SongsViewModel(
        Mock.Of<ILibraryCatalog>(),
        Mock.Of<ILibraryScanner>(),
        new PlayerViewModel(Mock.Of<IAudioPlayer>(), Mock.Of<ITrackMetadataReader>(), new ImmediateDispatcher()),
        new ImmediateDispatcher()));

    [Fact]
    public void Songs_IsTheViewModelGiven()
    {
        var songs = new SongsViewModel(
            Mock.Of<ILibraryCatalog>(),
            Mock.Of<ILibraryScanner>(),
            new PlayerViewModel(Mock.Of<IAudioPlayer>(), Mock.Of<ITrackMetadataReader>(), new ImmediateDispatcher()),
            new ImmediateDispatcher());

        var sut = new LibraryViewModel(songs);

        Assert.Same(songs, sut.Songs);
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
}
