using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class LibraryViewModelTests
{
    [Fact]
    public void SelectedSection_DefaultsToSongs()
    {
        var sut = new LibraryViewModel();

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
        var sut = new LibraryViewModel { SelectedSection = section };

        Assert.Equal(expectedMessage, sut.EmptyMessage);
    }

    [Fact]
    public void EmptyMessage_ForUndefinedSection_IsEmpty()
    {
        var sut = new LibraryViewModel { SelectedSection = (LibrarySection)(-1) };

        Assert.Equal(string.Empty, sut.EmptyMessage);
    }

    [Fact]
    public void SettingSelectedSection_RaisesPropertyChangedForItselfAndEmptyMessage()
    {
        var sut = new LibraryViewModel();
        var raisedProperties = new List<string?>();
        sut.PropertyChanged += (_, e) => raisedProperties.Add(e.PropertyName);

        sut.SelectedSection = LibrarySection.Albums;

        Assert.Contains(nameof(LibraryViewModel.SelectedSection), raisedProperties);
        Assert.Contains(nameof(LibraryViewModel.EmptyMessage), raisedProperties);
    }

    [Fact]
    public void SettingSelectedSection_ToSameValue_DoesNotRaisePropertyChanged()
    {
        var sut = new LibraryViewModel();
        var raised = false;
        sut.PropertyChanged += (_, _) => raised = true;

        sut.SelectedSection = LibrarySection.Songs;

        Assert.False(raised);
    }

    [Fact]
    public void SettingIsCompactLayout_DoesNotAffectEmptyMessage()
    {
        var sut = new LibraryViewModel();
        var raisedProperties = new List<string?>();
        sut.PropertyChanged += (_, e) => raisedProperties.Add(e.PropertyName);

        sut.IsCompactLayout = true;

        Assert.Contains(nameof(LibraryViewModel.IsCompactLayout), raisedProperties);
        Assert.DoesNotContain(nameof(LibraryViewModel.EmptyMessage), raisedProperties);
    }
}
