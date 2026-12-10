using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Audio.Enums;
using Panther.Core.Services;

namespace Panther.Core.ViewModels;

/// <summary>
/// Drives the player bar: play/pause, position, duration, volume and the track being played.
/// Events from <see cref="IAudioPlayer"/> arrive on audio threads, so they are marshalled to the
/// UI thread through <see cref="IUiDispatcher"/>.
/// </summary>
public partial class PlayerViewModel : ViewModelBase, IDisposable
{
    private const string NoTrackTitle = "No track playing";

    private readonly IAudioPlayer _player;
    private readonly ITrackMetadataReader _metadataReader;
    private readonly IUiDispatcher _dispatcher;

    private bool _isSeeking;
    private double _volume;

    public PlayerViewModel(IAudioPlayer player, ITrackMetadataReader metadataReader, IUiDispatcher dispatcher)
    {
        _player = player;
        _metadataReader = metadataReader;
        _dispatcher = dispatcher;

        _volume = player.Volume;

        _player.StateChanged += OnStateChanged;
        _player.PositionChanged += OnPositionChanged;
        _player.PlaybackCompleted += OnPlaybackCompleted;
        _player.PlaybackError += OnPlaybackError;
        _player.DeviceDisconnected += OnDeviceDisconnected;
    }

    [ObservableProperty]
    public partial string TrackTitle { get; private set; } = NoTrackTitle;

    [ObservableProperty]
    public partial string TrackSubtitle { get; private set; } = string.Empty;

    /// <summary>Encoded cover image of the current track (JPEG, PNG...), or null if it has none.</summary>
    [ObservableProperty]
    public partial byte[]? CoverArt { get; private set; }

    /// <summary>Codec, bitrate and sample rate of the current track, e.g. "FLAC · 1411 kbps · 44.1 kHz".</summary>
    [ObservableProperty]
    public partial string AudioInfo { get; private set; } = string.Empty;

    /// <summary>File of the current track, or null if nothing has been played yet.</summary>
    [ObservableProperty]
    public partial string? CurrentFilePath { get; private set; }

    [ObservableProperty]
    public partial bool HasTrack { get; private set; }

    [ObservableProperty]
    public partial bool IsPlaying { get; private set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>Playback position in seconds. Bound two-way to the position slider.</summary>
    [ObservableProperty]
    public partial double PositionSeconds { get; set; }

    [ObservableProperty]
    public partial double DurationSeconds { get; private set; }

    public string PositionText => FormatTime(PositionSeconds);

    public string DurationText => FormatTime(DurationSeconds);

    /// <summary>
    /// Volume in [0.0, 1.0]. The player maps it onto a logarithmic (decibel) scale, so the
    /// slider value is passed through unchanged. Changing it while muted unmutes.
    /// </summary>
    public double Volume
    {
        get => _volume;
        set
        {
            if (SetProperty(ref _volume, value))
            {
                IsMuted = false;
                _player.Volume = value;
            }
        }
    }

    /// <summary>
    /// Whether the output is silenced. The <see cref="Volume"/> setting is kept, so unmuting
    /// brings back the previous level.
    /// </summary>
    [ObservableProperty]
    public partial bool IsMuted { get; private set; }

    [RelayCommand]
    private void ToggleMute()
    {
        IsMuted = !IsMuted;
        _player.Volume = IsMuted ? 0.0 : Volume;
    }

    public async Task PlayFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ErrorMessage = null;

        try
        {
            await _player.PlayAsync(filePath, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return;
        }

        var metadata = _metadataReader.Read(filePath);
        CurrentFilePath = filePath;
        HasTrack = true;
        TrackTitle = metadata.Title;
        TrackSubtitle = BuildSubtitle(metadata);
        CoverArt = metadata.CoverArt;
        AudioInfo = BuildAudioInfo(metadata);
        DurationSeconds = _player.Duration?.TotalSeconds ?? 0;
        PositionSeconds = 0;
    }

    [RelayCommand]
    private async Task TogglePlayPauseAsync()
    {
        switch (_player.State)
        {
            case PlaybackState.Playing:
                _player.Pause();
                break;
            case PlaybackState.Paused:
                _player.Resume();
                break;
            case PlaybackState.Stopped when CurrentFilePath is { } filePath:
                await PlayFileAsync(filePath);
                break;
        }
    }

    /// <summary>Called when the user starts dragging the position slider: stops following the player.</summary>
    public void BeginSeek() => _isSeeking = true;

    /// <summary>Called when the user releases the position slider: applies the chosen position.</summary>
    public void CommitSeek()
    {
        if (!_isSeeking)
        {
            return;
        }

        _isSeeking = false;

        if (!HasTrack)
        {
            return;
        }

        try
        {
            _player.Seek(TimeSpan.FromSeconds(PositionSeconds));
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Formats seconds as <c>hh:mm:ss</c> (hours grow past two digits if needed).</summary>
    public static string FormatTime(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";
    }

    public void Dispose()
    {
        _player.StateChanged -= OnStateChanged;
        _player.PositionChanged -= OnPositionChanged;
        _player.PlaybackCompleted -= OnPlaybackCompleted;
        _player.PlaybackError -= OnPlaybackError;
        _player.DeviceDisconnected -= OnDeviceDisconnected;
        GC.SuppressFinalize(this);
    }

    partial void OnPositionSecondsChanged(double value) => OnPropertyChanged(nameof(PositionText));

    partial void OnDurationSecondsChanged(double value) => OnPropertyChanged(nameof(DurationText));

    private void OnStateChanged(object? sender, PlaybackState state) => _dispatcher.Post(() =>
    {
        IsPlaying = state == PlaybackState.Playing;

        if (state == PlaybackState.Stopped)
        {
            PositionSeconds = 0;
        }
    });

    private void OnPositionChanged(object? sender, TimeSpan position) => _dispatcher.Post(() =>
    {
        if (!_isSeeking)
        {
            PositionSeconds = position.TotalSeconds;
        }
    });

    private void OnPlaybackCompleted(object? sender, EventArgs e) => _dispatcher.Post(() => PositionSeconds = 0);

    private void OnPlaybackError(object? sender, Exception error) => _dispatcher.Post(() => ErrorMessage = error.Message);

    private void OnDeviceDisconnected(object? sender, EventArgs e) =>
        _dispatcher.Post(() => ErrorMessage = "The audio device was disconnected.");

    private static string BuildAudioInfo(TrackMetadata metadata)
    {
        string[] parts =
        [
            metadata.Codec,
            metadata.BitrateKbps > 0 ? $"{metadata.BitrateKbps} kbps" : string.Empty,
            metadata.SampleRateHz > 0
                ? string.Create(CultureInfo.InvariantCulture, $"{metadata.SampleRateHz / 1000.0:0.###} kHz")
                : string.Empty,
        ];

        return string.Join(" \u00b7 ", parts.Where(part => part.Length > 0));
    }

    private static string BuildSubtitle(TrackMetadata metadata) =>
        string.Join(" \u2014 ", new[] { metadata.Artist, metadata.Album }.Where(part => !string.IsNullOrWhiteSpace(part)));
}
