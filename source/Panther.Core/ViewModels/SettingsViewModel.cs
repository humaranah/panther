using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Panther.Core.Library;
using Panther.Core.Services;

namespace Panther.Core.ViewModels;

/// <summary>A row of the music folder list, carrying the command its remove button runs.</summary>
public sealed record MusicFolderItem(MusicFolder Folder, ICommand RemoveCommand)
{
    public string Path => Folder.Path;
}

/// <summary>
/// The library settings: music folders and library updates. It lives as long as the app, so a scan
/// keeps going, and stays visible, while the user browses other pages.
/// </summary>
public partial class SettingsViewModel(
    IMusicFolderStore folders,
    ILibraryScanner scanner,
    ILibraryIndex index,
    IFolderPicker picker,
    IUiDispatcher dispatcher,
    TimeProvider time,
    LibraryDefaults defaults) : ViewModelBase
{
    /// <summary>
    /// Run when the app starts: on first use, adds the user's music folder and scans it.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            if (defaults.MusicFolder is not { Length: > 0 } musicFolder
                || !await folders.TryAddDefaultFolderAsync(musicFolder))
            {
                return;
            }
        }
        catch (Exception ex)
        {
            ScanDetails = $"The library could not be opened: {ex.Message}";
            return;
        }

        await UpdateLibraryAsync(() => Task.CompletedTask);
    }

    public ObservableCollection<MusicFolderItem> Folders { get; } = [];

    public string FolderCountText => Folders.Count switch
    {
        0 => "No folders added",
        1 => "1 folder",
        var count => $"{count} folders",
    };

    /// <summary>Folders cannot change while they are being scanned.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddFolderCommand), nameof(RemoveFolderCommand), nameof(RefreshCommand))]
    public partial bool IsScanning { get; private set; }

    /// <summary>The progress of the current scan, or when the library was last updated.</summary>
    [ObservableProperty]
    public partial string ScanStatus { get; private set; } = string.Empty;

    /// <summary>The outcome of the last scan run from here, one fact per line.</summary>
    [ObservableProperty]
    public partial string ScanDetails { get; private set; } = string.Empty;

    private bool CanChangeLibrary => !IsScanning;

    public async Task LoadAsync()
    {
        try
        {
            await LoadFoldersAsync();

            if (!IsScanning)
            {
                await ShowLastScanAsync();
            }
        }
        catch (Exception ex)
        {
            ScanDetails = $"The library could not be opened: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanChangeLibrary))]
    private async Task AddFolderAsync()
    {
        if (await picker.PickFolderAsync() is { } path)
        {
            await UpdateLibraryAsync(() => folders.AddFolderAsync(path));
        }
    }

    // Scanning afterwards restores the tracks that another configured folder still contains.
    [RelayCommand(CanExecute = nameof(CanChangeLibrary))]
    private Task RemoveFolderAsync(MusicFolder folder) => UpdateLibraryAsync(() => folders.RemoveFolderAsync(folder.Id));

    [RelayCommand(CanExecute = nameof(CanChangeLibrary))]
    private Task RefreshAsync() => UpdateLibraryAsync(() => Task.CompletedTask);

    /// <summary>Applies a change to the folders and scans them, reporting the outcome.</summary>
    private async Task UpdateLibraryAsync(Func<Task> change)
    {
        IsScanning = true;
        ScanStatus = "Scanning folders…";
        ScanDetails = string.Empty;

        try
        {
            await change();
            await LoadFoldersAsync();
            ScanDetails = Describe(await scanner.ScanAsync(new Progress(this, dispatcher)));
        }
        catch (Exception ex)
        {
            ScanDetails = $"The library could not be updated: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }

        await LoadAsync();
    }

    private async Task LoadFoldersAsync()
    {
        var stored = await folders.GetFoldersAsync();
        Folders.Clear();

        foreach (var folder in stored)
        {
            Folders.Add(new MusicFolderItem(folder, RemoveFolderCommand));
        }

        OnPropertyChanged(nameof(FolderCountText));
    }

    private async Task ShowLastScanAsync() => ScanStatus = await index.GetLastScanAsync() is { } utc
        ? $"Last updated: {DescribeTime(utc)}"
        : "Never updated";

    private string DescribeTime(DateTime utc)
    {
        var now = time.GetUtcNow();
        var then = TimeZoneInfo.ConvertTime(new DateTimeOffset(utc), time.LocalTimeZone);
        var today = TimeZoneInfo.ConvertTime(now, time.LocalTimeZone).Date;

        return (now - then, (today - then.Date).Days) switch
        {
            ({ TotalMinutes: < 1 }, _) => "just now",
            (_, 0) => "today",
            (_, 1) => "yesterday",
            _ => then.ToString("d"),
        };
    }

    private static string Describe(ScanResult result)
    {
        string[] lines =
        [
            $"{result.Added} added, {result.Updated} updated, {result.Missing} removed",
            .. result.FailedFiles.Count switch
            {
                0 => Array.Empty<string>(),
                1 => ["1 file could not be read"],
                var count => [$"{count} files could not be read"],
            },
            .. result.UnavailableFolders.Select(folder => $"Folder not available: {folder}"),
        ];

        return string.Join('\n', lines);
    }

    // Reports come from the scanning thread, and a late one must not overwrite the final status.
    private sealed class Progress(SettingsViewModel owner, IUiDispatcher ui) : IProgress<ScanProgress>
    {
        public void Report(ScanProgress value) => ui.Post(() =>
        {
            if (owner.IsScanning && value.Total > 0)
            {
                owner.ScanStatus = $"Reading {value.Processed} of {value.Total} files…";
            }
        });
    }
}
