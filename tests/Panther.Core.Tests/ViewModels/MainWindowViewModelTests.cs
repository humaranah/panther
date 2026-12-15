using System.ComponentModel;
using Moq;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Library;
using Panther.Core.Services;
using Panther.Core.Tests.Fakes;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class MainWindowViewModelTests
{
    private readonly PlayerViewModel _player = new(
        new Mock<IAudioPlayer>().Object,
        new Mock<ITrackMetadataReader>().Object,
        new ImmediateDispatcher());

    private readonly SettingsViewModel _settings = new(
        new Mock<IMusicFolderStore>().Object,
        new Mock<ILibraryScanner>().Object,
        new Mock<ILibraryIndex>().Object,
        new Mock<IFolderPicker>().Object,
        new ImmediateDispatcher(),
        TimeProvider.System,
        new LibraryDefaults(string.Empty));

    private readonly LibraryViewModel _library;

    public MainWindowViewModelTests() => _library = new LibraryViewModel(
        new SongsViewModel(new Mock<ILibraryCatalog>().Object, new Mock<ILibraryScanner>().Object, _player, new ImmediateDispatcher()),
        new AlbumsViewModel(new Mock<ILibraryCatalog>().Object, new Mock<ILibraryScanner>().Object, _player, new ImmediateDispatcher()));

    private MainWindowViewModel CreateSut() => new(_player, _settings, _library);

    [Fact]
    public void SettingsPage_IsAlwaysTheSameInstance()
    {
        var sut = CreateSut();

        sut.NavigateTo("settings");

        Assert.Same(_settings, sut.CurrentPage);
    }

    [Fact]
    public void Player_IsTheInstanceGiven()
    {
        var sut = CreateSut();

        Assert.Same(_player, sut.Player);
    }

    [Fact]
    public void NowPlayingPage_SharesThePlayerWithTheWindow()
    {
        var sut = CreateSut();
        sut.NavigateTo("library");

        sut.NavigateTo("now-playing");

        var nowPlaying = Assert.IsType<NowPlayingViewModel>(sut.CurrentPage);
        Assert.Same(_player, nowPlaying.Player);
    }

    [Fact]
    public void CurrentPage_Default_SharesThePlayerWithTheWindow()
    {
        var sut = CreateSut();

        var nowPlaying = Assert.IsType<NowPlayingViewModel>(sut.CurrentPage);
        Assert.Same(_player, nowPlaying.Player);
    }

    [Fact]
    public void CurrentPage_DefaultsToNowPlayingViewModel()
    {
        var sut = CreateSut();

        Assert.IsType<NowPlayingViewModel>(sut.CurrentPage);
    }

    [Theory]
    [InlineData("library", typeof(LibraryViewModel))]
    [InlineData("playlists", typeof(PlaylistsViewModel))]
    [InlineData("settings", typeof(SettingsViewModel))]
    [InlineData("now-playing", typeof(NowPlayingViewModel))]
    public void NavigateTo_KnownTag_SwitchesCurrentPageToMatchingViewModel(string tag, Type expectedType)
    {
        var sut = CreateSut();

        sut.NavigateTo(tag);

        Assert.IsType(expectedType, sut.CurrentPage);
    }

    [Fact]
    public void NavigateTo_UnknownTag_LeavesCurrentPageUnchanged()
    {
        var sut = CreateSut();
        sut.NavigateTo("library");
        var pageBeforeNavigation = sut.CurrentPage;

        sut.NavigateTo("does-not-exist");

        Assert.Same(pageBeforeNavigation, sut.CurrentPage);
    }

    [Fact]
    public void LibraryPage_IsAlwaysTheSameInstance()
    {
        var sut = CreateSut();

        sut.NavigateTo("library");
        sut.NavigateTo("playlists");
        sut.NavigateTo("library");

        Assert.Same(_library, sut.CurrentPage);
    }

    [Fact]
    public void NavigateTo_SameTagTwice_ReplacesPlaylistsPageWithNewInstance()
    {
        var sut = CreateSut();
        sut.NavigateTo("playlists");
        var firstInstance = sut.CurrentPage;

        sut.NavigateTo("playlists");

        Assert.IsType<PlaylistsViewModel>(sut.CurrentPage);
        Assert.NotSame(firstInstance, sut.CurrentPage);
    }

    [Fact]
    public void NavigateTo_DifferentTag_RaisesPropertyChangedForCurrentPage()
    {
        var sut = CreateSut();
        var raisedProperties = new List<string?>();
        sut.PropertyChanged += (_, e) => raisedProperties.Add(e.PropertyName);

        sut.NavigateTo("settings");

        Assert.Contains(nameof(MainWindowViewModel.CurrentPage), raisedProperties);
    }

    [Fact]
    public void NavigateTo_UnknownTag_DoesNotRaisePropertyChanged()
    {
        var sut = CreateSut();
        var raised = false;
        sut.PropertyChanged += (_, _) => raised = true;

        sut.NavigateTo("does-not-exist");

        Assert.False(raised);
    }

    [Fact]
    public void WindowTitleAndChromeTitle_AreMutuallyExclusiveBasedOnPlatform()
    {
        var sut = CreateSut();

        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(string.Empty, sut.WindowTitle);
            Assert.Equal("Panther", sut.ChromeTitle);
        }
        else
        {
            Assert.Equal("Panther", sut.WindowTitle);
            Assert.Equal(string.Empty, sut.ChromeTitle);
        }
    }
}
