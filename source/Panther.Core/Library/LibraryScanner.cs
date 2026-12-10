namespace Panther.Core.Library;

public sealed class LibraryScanner(
    IMusicFolderStore folders,
    IMusicFileSource files,
    ILocalTrackReader reader,
    ILibraryIndex index) : ILibraryScanner
{
    // Limits how many tracks, with their cover art, are held in memory and lost on cancellation.
    private const int BatchSize = 100;

    // Reading tags is mostly disk access, which does not improve with many concurrent readers.
    private static readonly int Readers = Math.Min(Environment.ProcessorCount, 4);

    private readonly SemaphoreSlim _oneScanAtATime = new(1);

    public event EventHandler? LibraryChanged;

    /// <summary>A file to read, with the folder it belongs to.</summary>
    private sealed record PendingFile(long FolderId, string Path, bool IsNew);

    private sealed class Tally
    {
        public int Added;
        public int Updated;
        public int Missing;
        public List<string> FailedFiles { get; } = [];
        public List<string> UnavailableFolders { get; } = [];

        public ScanResult ToResult() => new(Added, Updated, Missing, FailedFiles, UnavailableFolders);
    }

    public async Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        await _oneScanAtATime.WaitAsync(cancellationToken);

        try
        {
            // Walking the folders is synchronous, so the whole scan runs off the caller's thread.
            return await Task.Run(() => ScanFoldersAsync(progress, cancellationToken), cancellationToken);
        }
        finally
        {
            _oneScanAtATime.Release();
        }
    }

    private async Task<ScanResult> ScanFoldersAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        var tally = new Tally();

        try
        {
            List<PendingFile> pending = [];

            foreach (var group in GroupNested(await folders.GetFoldersAsync(cancellationToken)))
            {
                pending.AddRange(await CompareAsync(group, tally, cancellationToken));
            }

            await ReadAndSaveAsync(pending, tally, progress, cancellationToken);
            await index.SetLastScanAsync(DateTime.UtcNow, cancellationToken);
            return tally.ToResult();
        }
        finally
        {
            // What was saved before a failure or a cancellation is already in the library.
            if (tally.Added + tally.Updated + tally.Missing > 0)
            {
                LibraryChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// Finds which files of a folder need to be read, and hides the ones that are gone.
    /// </summary>
    private async Task<IReadOnlyList<PendingFile>> CompareAsync(
        IReadOnlyList<MusicFolder> group,
        Tally tally,
        CancellationToken cancellationToken)
    {
        var root = group[0];
        List<LocalAudioFile> found = [];

        try
        {
            foreach (var file in files.Enumerate(root.Path))
            {
                cancellationToken.ThrowIfCancellationRequested();
                found.Add(file);
            }
        }
        catch (DirectoryNotFoundException)
        {
            // A disconnected drive: its tracks are hidden until it is back.
            tally.UnavailableFolders.Add(root.Path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An incomplete listing says nothing about which files are gone.
            tally.UnavailableFolders.Add(root.Path);
            return [];
        }

        Dictionary<string, IndexedFile> known = [];

        foreach (var folder in group)
        {
            foreach (var (uri, indexed) in await index.GetIndexedFilesAsync(folder.Id, cancellationToken))
            {
                known[uri] = indexed;
            }
        }

        var present = found.Select(file => file.Path).ToHashSet();
        TrackLocation[] gone =
        [
            .. known
                .Where(entry => !entry.Value.IsMissing && !present.Contains(entry.Key))
                .Select(entry => new TrackLocation(TrackSourceKind.Local, entry.Key)),
        ];

        if (gone.Length > 0)
        {
            await index.MarkMissingAsync(gone, cancellationToken);
            tally.Missing += gone.Length;
        }

        return
        [
            .. found
                .Where(file => !known.TryGetValue(file.Path, out var indexed) || indexed.IsMissing || indexed.File != file.Stamp)
                .Select(file => new PendingFile(root.Id, file.Path, !known.ContainsKey(file.Path))),
        ];
    }

    private async Task ReadAndSaveAsync(
        IReadOnlyList<PendingFile> pending,
        Tally tally,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var processed = 0;
        progress?.Report(new ScanProgress(processed, pending.Count));

        // Pending files come grouped by folder, and each batch is saved to a single one.
        foreach (var batch in pending.GroupBy(file => file.FolderId).SelectMany(folder => folder.Chunk(BatchSize)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tracks = await ReadAsync(batch, cancellationToken);
            await index.SaveAsync(batch[0].FolderId, [.. tracks.OfType<ScannedTrack>()], cancellationToken);

            foreach (var (file, track) in batch.Zip(tracks))
            {
                if (track is null)
                {
                    tally.FailedFiles.Add(file.Path);
                }
                else if (file.IsNew)
                {
                    tally.Added++;
                }
                else
                {
                    tally.Updated++;
                }
            }

            processed += batch.Length;
            progress?.Report(new ScanProgress(processed, pending.Count));
        }
    }

    private async Task<ScannedTrack?[]> ReadAsync(PendingFile[] batch, CancellationToken cancellationToken)
    {
        var tracks = new ScannedTrack?[batch.Length];
        var options = new ParallelOptions { MaxDegreeOfParallelism = Readers, CancellationToken = cancellationToken };

        await Parallel.ForAsync(0, batch.Length, options, (i, _) =>
        {
            tracks[i] = TryRead(batch[i].Path);
            return ValueTask.CompletedTask;
        });

        return tracks;
    }

    private ScannedTrack? TryRead(string path)
    {
        try
        {
            return reader.Read(path);
        }
        catch (Exception)
        {
            // Tag parsers can fail in unforeseen ways on malformed files: one must not stop the scan.
            return null;
        }
    }

    /// <summary>
    /// Groups each folder with the configured folders inside it, outermost first, so that
    /// overlapping folders are walked only once.
    /// </summary>
    private static IEnumerable<IReadOnlyList<MusicFolder>> GroupNested(IReadOnlyList<MusicFolder> configured)
    {
        List<List<MusicFolder>> groups = [];

        foreach (var folder in configured.OrderBy(folder => folder.Path.Length))
        {
            if (groups.FirstOrDefault(group => IsInside(folder.Path, group[0].Path)) is { } outer)
            {
                outer.Add(folder);
            }
            else
            {
                groups.Add([folder]);
            }
        }

        return groups;
    }

    private static bool IsInside(string path, string folder) => path.StartsWith(
        Path.EndsInDirectorySeparator(folder) ? folder : folder + Path.DirectorySeparatorChar,
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
