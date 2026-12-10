using Moq;
using Panther.Core.Library;

namespace Panther.Core.Tests.Library;

public class LibraryScannerTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "Music");
    private static readonly FileStamp Stamp = new(100, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private readonly Mock<IMusicFolderStore> _folders = new();
    private readonly Mock<IMusicFileSource> _files = new();
    private readonly Mock<ILocalTrackReader> _reader = new();
    private readonly Mock<ILibraryIndex> _index = new();
    private readonly List<(long Folder, string Uri)> _saved = [];
    private readonly List<string> _missing = [];

    public LibraryScannerTests()
    {
        SetFolders(new MusicFolder(1, Root));
        SetIndexed(1);
        _reader.Setup(r => r.Read(It.IsAny<string>())).Returns((string path) => Track(path));
        _index.Setup(i => i.SaveAsync(It.IsAny<long>(), It.IsAny<IReadOnlyCollection<ScannedTrack>>(), It.IsAny<CancellationToken>()))
            .Callback((long folder, IReadOnlyCollection<ScannedTrack> tracks, CancellationToken _) =>
                _saved.AddRange(tracks.Select(track => (folder, track.Location.Uri))))
            .Returns(Task.CompletedTask);
        _index.Setup(i => i.MarkMissingAsync(It.IsAny<IReadOnlyCollection<TrackLocation>>(), It.IsAny<CancellationToken>()))
            .Callback((IReadOnlyCollection<TrackLocation> locations, CancellationToken _) =>
                _missing.AddRange(locations.Select(location => location.Uri)))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task ScanAsync_NewFiles_AreReadAndSaved()
    {
        SetFiles(Root, Audio("a.flac"), Audio("b.mp3"));

        var result = await Scan();

        Assert.Equal((2, 0, 0), (result.Added, result.Updated, result.Missing));
        Assert.Equal([(1L, PathOf("a.flac")), (1L, PathOf("b.mp3"))], _saved);
    }

    [Fact]
    public async Task ScanAsync_UnchangedFiles_AreNotReadAgain()
    {
        SetFiles(Root, Audio("a.flac"));
        SetIndexed(1, ("a.flac", new IndexedFile(Stamp, false)));

        var result = await Scan();

        Assert.Equal((0, 0, 0), (result.Added, result.Updated, result.Missing));
        _reader.Verify(r => r.Read(It.IsAny<string>()), Times.Never);
    }

    public static TheoryData<IndexedFile> OutdatedEntries => new()
    {
        new IndexedFile(Stamp with { SizeBytes = 99 }, false),
        new IndexedFile(Stamp with { LastWriteTimeUtc = Stamp.LastWriteTimeUtc.AddSeconds(-1) }, false),
        new IndexedFile(Stamp, true),
    };

    [Theory]
    [MemberData(nameof(OutdatedEntries))]
    public async Task ScanAsync_ChangedOrReappearedFile_IsReadAgain(IndexedFile indexed)
    {
        SetFiles(Root, Audio("a.flac"));
        SetIndexed(1, ("a.flac", indexed));

        var result = await Scan();

        Assert.Equal((0, 1), (result.Added, result.Updated));
        Assert.Single(_saved);
    }

    [Fact]
    public async Task ScanAsync_DeletedFile_IsMarkedMissingOnce()
    {
        SetFiles(Root);
        SetIndexed(1, ("a.flac", new IndexedFile(Stamp, false)), ("b.flac", new IndexedFile(Stamp, true)));

        var result = await Scan();

        Assert.Equal(1, result.Missing);
        Assert.Equal([PathOf("a.flac")], _missing);
    }

    [Fact]
    public async Task ScanAsync_UnavailableFolder_HidesItsTracksAndScansTheOthers()
    {
        var other = Path.Combine(Path.GetTempPath(), "Other");
        SetFolders(new MusicFolder(1, Root), new MusicFolder(2, other));
        SetIndexed(2);
        _files.Setup(f => f.Enumerate(Root)).Throws<DirectoryNotFoundException>();
        SetIndexed(1, ("a.flac", new IndexedFile(Stamp, false)));
        SetFiles(other, new LocalAudioFile(Path.Combine(other, "c.flac"), Stamp));

        var result = await Scan();

        Assert.Equal([Root], result.UnavailableFolders);
        Assert.Equal([PathOf("a.flac")], _missing);
        Assert.Equal(1, result.Added);
    }

    [Fact]
    public async Task ScanAsync_FolderFailingMidway_LeavesItsTracksAsTheyWere()
    {
        _files.Setup(f => f.Enumerate(Root)).Throws<IOException>();
        SetIndexed(1, ("a.flac", new IndexedFile(Stamp, false)));

        var result = await Scan();

        Assert.Equal([Root], result.UnavailableFolders);
        Assert.Empty(_missing);
    }

    [Fact]
    public async Task ScanAsync_UnreadableFiles_AreReportedAndTheRestSaved()
    {
        SetFiles(Root, Audio("bad.flac"), Audio("crash.flac"), Audio("good.flac"));
        _reader.Setup(r => r.Read(PathOf("bad.flac"))).Returns((ScannedTrack?)null);
        _reader.Setup(r => r.Read(PathOf("crash.flac"))).Throws<ArgumentOutOfRangeException>();

        var result = await Scan();

        Assert.Equal([PathOf("bad.flac"), PathOf("crash.flac")], result.FailedFiles);
        Assert.Equal(1, result.Added);
        Assert.Equal([(1L, PathOf("good.flac"))], _saved);
        Assert.Empty(_missing);
    }

    [Fact]
    public async Task ScanAsync_NestedFolders_ScansTheOuterOneWithTheEntriesOfBoth()
    {
        var nested = Path.Combine(Root, "Jazz");
        SetFolders(new MusicFolder(2, nested), new MusicFolder(1, Root));
        SetFiles(Root, Audio(Path.Combine("Jazz", "a.flac")), Audio("b.flac"));
        SetIndexed(2,
            (Path.Combine("Jazz", "a.flac"), new IndexedFile(Stamp, false)),
            (Path.Combine("Jazz", "gone.flac"), new IndexedFile(Stamp, false)));

        var result = await Scan();

        _files.Verify(f => f.Enumerate(nested), Times.Never);
        Assert.Equal([(1L, PathOf("b.flac"))], _saved);
        Assert.Equal([PathOf(Path.Combine("Jazz", "gone.flac"))], _missing);
        Assert.Equal(1, result.Added);
    }

    [Fact]
    public async Task ScanAsync_FolderWithSharedNamePrefix_IsNotTakenAsNested()
    {
        var sibling = Root + " 2";
        SetFolders(new MusicFolder(1, Root), new MusicFolder(2, sibling));
        SetIndexed(2);
        SetFiles(Root);
        SetFiles(sibling);

        await Scan();

        _files.Verify(f => f.Enumerate(sibling), Times.Once);
    }

    [Fact]
    public async Task ScanAsync_ManyFiles_SavesInBatchesAndReportsProgress()
    {
        SetFiles(Root, [.. Enumerable.Range(0, 250).Select(i => Audio($"{i}.flac"))]);
        List<ScanProgress> reports = [];
        var progress = new Mock<IProgress<ScanProgress>>();
        progress.Setup(p => p.Report(It.IsAny<ScanProgress>())).Callback<ScanProgress>(reports.Add);

        await CreateScanner().ScanAsync(progress.Object);

        Assert.Equal([new(0, 250), new(100, 250), new(200, 250), new(250, 250)], reports);
        _index.Verify(i => i.SaveAsync(1, It.IsAny<IReadOnlyCollection<ScannedTrack>>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task ScanAsync_Cancelled_StopsAfterTheCurrentBatch()
    {
        SetFiles(Root, [.. Enumerable.Range(0, 250).Select(i => Audio($"{i}.flac"))]);
        using var cancellation = new CancellationTokenSource();
        var progress = new Mock<IProgress<ScanProgress>>();
        progress.Setup(p => p.Report(It.Is<ScanProgress>(r => r.Processed == 100))).Callback(cancellation.Cancel);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateScanner().ScanAsync(progress.Object, cancellation.Token));

        Assert.Equal(100, _saved.Count);
        _index.Verify(i => i.SetLastScanAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ScanAsync_Completed_RecordsWhenItFinished()
    {
        SetFiles(Root);
        var before = DateTime.UtcNow;

        await Scan();

        _index.Verify(i => i.SetLastScanAsync(
            It.Is<DateTime>(time => time >= before && time <= DateTime.UtcNow), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task ScanAsync_FindingChanges_RaisesLibraryChangedOnceBeforeReturning()
    {
        SetFiles(Root, Audio("a.flac"), Audio("b.flac"));
        var scanner = CreateScanner();
        var raised = 0;
        scanner.LibraryChanged += (_, _) => raised++;

        await scanner.ScanAsync();

        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task ScanAsync_WithoutChanges_DoesNotRaiseLibraryChanged()
    {
        SetFiles(Root, Audio("a.flac"));
        SetIndexed(1, ("a.flac", new IndexedFile(Stamp, false)));
        var scanner = CreateScanner();
        var raised = false;
        scanner.LibraryChanged += (_, _) => raised = true;

        await scanner.ScanAsync();

        Assert.False(raised);
    }

    [Fact]
    public async Task ScanAsync_CancelledAfterSavingSomething_RaisesLibraryChanged()
    {
        SetFiles(Root, [.. Enumerable.Range(0, 150).Select(i => Audio($"{i}.flac"))]);
        using var cancellation = new CancellationTokenSource();
        _index.Setup(i => i.SaveAsync(It.IsAny<long>(), It.IsAny<IReadOnlyCollection<ScannedTrack>>(), It.IsAny<CancellationToken>()))
            .Callback(cancellation.Cancel)
            .Returns(Task.CompletedTask);
        var scanner = CreateScanner();
        var raised = false;
        scanner.LibraryChanged += (_, _) => raised = true;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => scanner.ScanAsync(cancellationToken: cancellation.Token));

        Assert.True(raised);
    }

    private LibraryScanner CreateScanner() => new(_folders.Object, _files.Object, _reader.Object, _index.Object);

    private Task<ScanResult> Scan() => CreateScanner().ScanAsync();

    private static string PathOf(string name) => Path.Combine(Root, name);

    private static LocalAudioFile Audio(string name) => new(PathOf(name), Stamp);

    private void SetFolders(params MusicFolder[] folders) =>
        _folders.Setup(f => f.GetFoldersAsync(It.IsAny<CancellationToken>())).ReturnsAsync(folders);

    private void SetFiles(string folder, params LocalAudioFile[] files) =>
        _files.Setup(f => f.Enumerate(folder)).Returns(files);

    private void SetIndexed(long folder, params (string Name, IndexedFile File)[] entries) =>
        _index.Setup(i => i.GetIndexedFilesAsync(folder, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.ToDictionary(entry => PathOf(entry.Name), entry => entry.File));

    private static ScannedTrack Track(string path) => new(
        new TrackLocation(TrackSourceKind.Local, path),
        new TrackTags(Path.GetFileNameWithoutExtension(path)),
        new AudioProperties("FLAC", TimeSpan.FromSeconds(1), null, null, null, null),
        Stamp);
}
