using System.ComponentModel;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class MainWindowViewModelTests
{
    [Fact]
    public void CurrentPage_DefaultsToNowPlayingViewModel()
    {
        var sut = new MainWindowViewModel();

        Assert.IsType<NowPlayingViewModel>(sut.CurrentPage);
    }

    [Theory]
    [InlineData("library", typeof(LibraryViewModel))]
    [InlineData("playlists", typeof(PlaylistsViewModel))]
    [InlineData("settings", typeof(SettingsViewModel))]
    [InlineData("now-playing", typeof(NowPlayingViewModel))]
    public void NavigateTo_KnownTag_SwitchesCurrentPageToMatchingViewModel(string tag, Type expectedType)
    {
        var sut = new MainWindowViewModel();

        sut.NavigateTo(tag);

        Assert.IsType(expectedType, sut.CurrentPage);
    }

    [Fact]
    public void NavigateTo_UnknownTag_LeavesCurrentPageUnchanged()
    {
        var sut = new MainWindowViewModel();
        sut.NavigateTo("library");
        var pageBeforeNavigation = sut.CurrentPage;

        sut.NavigateTo("does-not-exist");

        Assert.Same(pageBeforeNavigation, sut.CurrentPage);
    }

    [Fact]
    public void NavigateTo_SameTagTwice_ReplacesCurrentPageWithNewInstance()
    {
        var sut = new MainWindowViewModel();
        sut.NavigateTo("library");
        var firstInstance = sut.CurrentPage;

        sut.NavigateTo("library");

        Assert.IsType<LibraryViewModel>(sut.CurrentPage);
        Assert.NotSame(firstInstance, sut.CurrentPage);
    }

    [Fact]
    public void NavigateTo_DifferentTag_RaisesPropertyChangedForCurrentPage()
    {
        var sut = new MainWindowViewModel();
        var raisedProperties = new List<string?>();
        sut.PropertyChanged += (_, e) => raisedProperties.Add(e.PropertyName);

        sut.NavigateTo("settings");

        Assert.Contains(nameof(MainWindowViewModel.CurrentPage), raisedProperties);
    }

    [Fact]
    public void NavigateTo_UnknownTag_DoesNotRaisePropertyChanged()
    {
        var sut = new MainWindowViewModel();
        var raised = false;
        sut.PropertyChanged += (_, _) => raised = true;

        sut.NavigateTo("does-not-exist");

        Assert.False(raised);
    }

    [Fact]
    public void WindowTitleAndChromeTitle_AreMutuallyExclusiveBasedOnPlatform()
    {
        var sut = new MainWindowViewModel();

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
