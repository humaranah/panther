using Moq;
using Panther.Core.Library;
using Panther.Core.Services;
using Panther.Core.Tests.Fakes;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class SettingsViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 15, 0, 0, TimeSpan.Zero);
    private static readonly ScanResult NothingNew = new(0, 0, 0, [], []);

    private readonly Mock<IMusicFolderStore> _folders = new();
    private readonly Mock<ILibraryScanner> _scanner = new();
    private readonly Mock<ILibraryIndex> _index = new();
    private readonly Mock<IFolderPicker> _picker = new();
    private readonly List<MusicFolder> _stored = [];

    public SettingsViewModelTests()
    {
        _folders.Setup(f => f.GetFoldersAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => [.. _stored]);
        _folders.Setup(f => f.AddFolderAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string path, CancellationToken _) =>
            {
                _stored.Add(new MusicFolder(_stored.Count + 1, path));
                return _stored[^1];
            });
        _folders.Setup(f => f.RemoveFolderAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Callback((long id, CancellationToken _) => _stored.RemoveAll(folder => folder.Id == id))
            .Returns(Task.CompletedTask);
        SetScan(() => Task.FromResult(NothingNew));
    }

    [Theory]
    [InlineData(0, "No folders added")]
    [InlineData(1, "1 folder")]
    [InlineData(3, "3 folders")]
    public async Task LoadAsync_ShowsTheFoldersAndTheirCount(int count, string expected)
    {
        _stored.AddRange(Enumerable.Range(1, count).Select(i => new MusicFolder(i, $"folder{i}")));
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal(_stored, sut.Folders.Select(item => item.Folder));
        Assert.Equal(expected, sut.FolderCountText);
    }

    public static TheoryData<TimeSpan?, string> LastScans => new()
    {
        { null, "Never updated" },
        { TimeSpan.FromSeconds(30), "Last updated: just now" },
        { TimeSpan.FromHours(2), "Last updated: today" },
        { TimeSpan.FromHours(20), "Last updated: yesterday" },
        { TimeSpan.FromDays(9), "Last updated: 3/1/2026" },
    };

    [Theory]
    [MemberData(nameof(LastScans))]
    public async Task LoadAsync_ShowsWhenTheLibraryWasUpdated(TimeSpan? age, string expected)
    {
        using var culture = new InvariantUsCulture();
        _index.Setup(i => i.GetLastScanAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(age is { } elapsed ? (Now - elapsed).UtcDateTime : null);
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal(expected, sut.ScanStatus);
    }

    [Fact]
    public async Task AddFolder_PickedFolder_IsAddedAndScanned()
    {
        _picker.Setup(p => p.PickFolderAsync()).ReturnsAsync("music");
        var sut = CreateSut();

        await sut.AddFolderCommand.ExecuteAsync(null);

        Assert.Equal("music", Assert.Single(sut.Folders).Path);
        VerifyScans(Times.Once());
    }

    [Fact]
    public async Task AddFolder_Cancelled_DoesNothing()
    {
        var sut = CreateSut();

        await sut.AddFolderCommand.ExecuteAsync(null);

        Assert.Empty(sut.Folders);
        VerifyScans(Times.Never());
    }

    [Fact]
    public async Task RemoveFolder_FromItsItem_RemovesItAndScans()
    {
        _stored.Add(new MusicFolder(7, "music"));
        var sut = CreateSut();
        await sut.LoadAsync();
        var item = sut.Folders.Single();

        item.RemoveCommand.Execute(item.Folder);
        await sut.RemoveFolderCommand.ExecutionTask!;

        Assert.Empty(sut.Folders);
        _folders.Verify(f => f.RemoveFolderAsync(7, It.IsAny<CancellationToken>()));
        VerifyScans(Times.Once());
    }

    [Fact]
    public async Task Refresh_WhileScanning_ShowsProgressAndBlocksChanges()
    {
        var scan = new TaskCompletionSource<ScanResult>();
        IProgress<ScanProgress> progress = null!;
        _scanner.Setup(s => s.ScanAsync(It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
            .Returns((IProgress<ScanProgress> p, CancellationToken _) =>
            {
                progress = p;
                return scan.Task;
            });
        var sut = CreateSut();

        var refresh = sut.RefreshCommand.ExecuteAsync(null);

        Assert.True(sut.IsScanning);
        Assert.Equal("Scanning folders…", sut.ScanStatus);
        Assert.False(sut.RefreshCommand.CanExecute(null));
        Assert.False(sut.AddFolderCommand.CanExecute(null));
        Assert.False(sut.RemoveFolderCommand.CanExecute(new MusicFolder(1, "music")));
        progress.Report(new ScanProgress(100, 250));
        Assert.Equal("Reading 100 of 250 files…", sut.ScanStatus);

        scan.SetResult(NothingNew);
        await refresh;

        Assert.False(sut.IsScanning);
        Assert.True(sut.RefreshCommand.CanExecute(null));
        progress.Report(new ScanProgress(250, 250));
        Assert.NotEqual("Reading 250 of 250 files…", sut.ScanStatus);
    }

    [Fact]
    public async Task Refresh_ReportsWhatChangedAndWhatFailed()
    {
        SetScan(() => Task.FromResult(new ScanResult(5, 2, 1, ["bad.flac"], [@"E:\Music"])));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(
            """
            5 added, 2 updated, 1 removed
            1 file could not be read
            Folder not available: E:\Music
            """.ReplaceLineEndings("\n"),
            sut.ScanDetails);
    }

    [Fact]
    public async Task Refresh_Failing_ShowsTheError()
    {
        SetScan(() => Task.FromException<ScanResult>(new IOException("Disk full")));
        var sut = CreateSut();

        await sut.RefreshCommand.ExecuteAsync(null);

        Assert.False(sut.IsScanning);
        Assert.Equal("The library could not be updated: Disk full", sut.ScanDetails);
    }

    [Fact]
    public async Task InitializeAsync_DefaultFolderAdded_ScansIt()
    {
        _folders.Setup(f => f.TryAddDefaultFolderAsync("Music", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var sut = CreateSut();

        await sut.InitializeAsync();

        VerifyScans(Times.Once());
    }

    [Theory]
    [InlineData("Music")]
    [InlineData("")]
    public async Task InitializeAsync_NothingAdded_DoesNotScan(string defaultFolder)
    {
        var sut = CreateSut(defaultFolder);

        await sut.InitializeAsync();

        VerifyScans(Times.Never());
        _folders.Verify(
            f => f.TryAddDefaultFolderAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(defaultFolder.Length > 0 ? 1 : 0));
    }

    [Fact]
    public async Task InitializeAsync_Failing_ShowsTheError()
    {
        _folders.Setup(f => f.TryAddDefaultFolderAsync("Music", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Disk full"));
        var sut = CreateSut();

        await sut.InitializeAsync();

        Assert.Equal("The library could not be opened: Disk full", sut.ScanDetails);
    }

    private SettingsViewModel CreateSut(string defaultFolder = "Music") => new(
        _folders.Object,
        _scanner.Object,
        _index.Object,
        _picker.Object,
        new ImmediateDispatcher(),
        Mock.Of<TimeProvider>(t => t.GetUtcNow() == Now && t.LocalTimeZone == TimeZoneInfo.Utc),
        new LibraryDefaults(defaultFolder));

    private void SetScan(Func<Task<ScanResult>> scan) =>
        _scanner.Setup(s => s.ScanAsync(It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
            .Returns(scan);

    private void VerifyScans(Times times) =>
        _scanner.Verify(s => s.ScanAsync(It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()), times);

    private sealed class InvariantUsCulture : IDisposable
    {
        private readonly System.Globalization.CultureInfo _previous = System.Globalization.CultureInfo.CurrentCulture;

        public InvariantUsCulture() =>
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");

        public void Dispose() => System.Globalization.CultureInfo.CurrentCulture = _previous;
    }
}
