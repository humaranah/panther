using Moq;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Audio.Enums;
using Panther.Core.Services;
using Panther.Core.Tests.Fakes;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class PlayerViewModelTests
{
    private const string FilePath = @"C:\music\song.flac";
    private static readonly TrackMetadata Metadata = new("Midnight Prowl", "The Night Cats", "Nine Lives");

    private readonly Mock<IAudioPlayer> _player = new();
    private readonly Mock<ITrackMetadataReader> _metadata = new();

    public PlayerViewModelTests()
    {
        _player.SetupGet(p => p.Volume).Returns(1.0);
        _player.SetupGet(p => p.Duration).Returns(TimeSpan.FromSeconds(125));
        _metadata.Setup(m => m.Read(It.IsAny<string>())).Returns(Metadata);
    }

    private PlayerViewModel CreateSut(IUiDispatcher? dispatcher = null) =>
        new(_player.Object, _metadata.Object, dispatcher ?? new ImmediateDispatcher());

    private void RaiseState(PlaybackState state)
    {
        _player.SetupGet(p => p.State).Returns(state);
        _player.Raise(p => p.StateChanged += null, _player.Object, state);
    }

    private void RaisePosition(double seconds) =>
        _player.Raise(p => p.PositionChanged += null, _player.Object, TimeSpan.FromSeconds(seconds));

    // ---- Initial state and volume ----

    [Fact]
    public void Constructor_StartsWithNoTrack()
    {
        var sut = CreateSut();

        Assert.False(sut.HasTrack);
        Assert.False(sut.IsPlaying);
        Assert.Equal("No track playing", sut.TrackTitle);
        Assert.Equal(string.Empty, sut.TrackSubtitle);
        Assert.Equal(0, sut.PositionSeconds);
        Assert.Equal("00:00:00", sut.PositionText);
        Assert.Equal("00:00:00", sut.DurationText);
    }

    [Fact]
    public void Constructor_TakesInitialVolumeFromPlayer()
    {
        _player.SetupGet(p => p.Volume).Returns(0.4);

        var sut = CreateSut();

        Assert.Equal(0.4, sut.Volume);
    }

    [Fact]
    public void Volume_WhenSet_IsAppliedToPlayer()
    {
        var sut = CreateSut();

        sut.Volume = 0.25;

        _player.VerifySet(p => p.Volume = 0.25, Times.Once);
    }

    // ---- Playing a file ----

    [Fact]
    public async Task PlayFileAsync_PlaysFileAndShowsItsMetadata()
    {
        var sut = CreateSut();

        await sut.PlayFileAsync(FilePath);

        _player.Verify(p => p.PlayAsync(FilePath, It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(sut.HasTrack);
        Assert.Equal("Midnight Prowl", sut.TrackTitle);
        Assert.Equal("The Night Cats \u2014 Nine Lives", sut.TrackSubtitle);
        Assert.Equal(125, sut.DurationSeconds);
        Assert.Equal("00:02:05", sut.DurationText);
        Assert.Null(sut.ErrorMessage);
    }

    [Theory]
    [InlineData("The Night Cats", "", "The Night Cats")]
    [InlineData("", "Nine Lives", "Nine Lives")]
    [InlineData("", "", "")]
    public async Task PlayFileAsync_SubtitleOmitsEmptyParts(string artist, string album, string expected)
    {
        _metadata.Setup(m => m.Read(FilePath)).Returns(new TrackMetadata("Song", artist, album));
        var sut = CreateSut();

        await sut.PlayFileAsync(FilePath);

        Assert.Equal(expected, sut.TrackSubtitle);
    }

    [Fact]
    public async Task PlayFileAsync_WhenPlayerThrows_ReportsErrorAndKeepsNoTrack()
    {
        _player.Setup(p => p.PlayAsync(FilePath, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotSupportedException("Unsupported format"));
        var sut = CreateSut();

        await sut.PlayFileAsync(FilePath);

        Assert.False(sut.HasTrack);
        Assert.Equal("Unsupported format", sut.ErrorMessage);
    }

    [Fact]
    public async Task PlayFileAsync_AfterAnError_ClearsTheError()
    {
        _player.SetupSequence(p => p.PlayAsync(FilePath, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("boom"))
            .Returns(Task.CompletedTask);
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);

        await sut.PlayFileAsync(FilePath);

        Assert.Null(sut.ErrorMessage);
        Assert.True(sut.HasTrack);
    }

    // ---- Play / pause ----

    [Fact]
    public async Task TogglePlayPause_WhilePlaying_Pauses()
    {
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);
        RaiseState(PlaybackState.Playing);

        await sut.TogglePlayPauseCommand.ExecuteAsync(null);

        _player.Verify(p => p.Pause(), Times.Once);
        _player.Verify(p => p.Resume(), Times.Never);
    }

    [Fact]
    public async Task TogglePlayPause_WhilePaused_Resumes()
    {
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);
        RaiseState(PlaybackState.Paused);

        await sut.TogglePlayPauseCommand.ExecuteAsync(null);

        _player.Verify(p => p.Resume(), Times.Once);
        _player.Verify(p => p.Pause(), Times.Never);
    }

    [Fact]
    public async Task TogglePlayPause_WhenStoppedAfterATrack_PlaysItAgain()
    {
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);
        RaiseState(PlaybackState.Stopped);

        await sut.TogglePlayPauseCommand.ExecuteAsync(null);

        _player.Verify(p => p.PlayAsync(FilePath, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task TogglePlayPause_WithoutTrack_DoesNothing()
    {
        var sut = CreateSut();

        await sut.TogglePlayPauseCommand.ExecuteAsync(null);

        _player.Verify(p => p.PlayAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _player.Verify(p => p.Pause(), Times.Never);
        _player.Verify(p => p.Resume(), Times.Never);
    }

    [Theory]
    [InlineData(PlaybackState.Playing, true)]
    [InlineData(PlaybackState.Paused, false)]
    [InlineData(PlaybackState.Stopped, false)]
    [InlineData(PlaybackState.Opening, false)]
    public void StateChanged_UpdatesIsPlaying(PlaybackState state, bool expected)
    {
        var sut = CreateSut();

        RaiseState(state);

        Assert.Equal(expected, sut.IsPlaying);
    }

    [Fact]
    public async Task StateChanged_ToStopped_ResetsPosition()
    {
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);
        RaisePosition(30);

        RaiseState(PlaybackState.Stopped);

        Assert.Equal(0, sut.PositionSeconds);
    }

    // ---- Position ----

    [Fact]
    public void PositionChanged_UpdatesPositionAndText()
    {
        var sut = CreateSut();

        RaisePosition(65.5);

        Assert.Equal(65.5, sut.PositionSeconds);
        Assert.Equal("00:01:05", sut.PositionText);
    }

    [Fact]
    public void PositionChanged_WhileSeeking_IsIgnored()
    {
        var sut = CreateSut();
        sut.BeginSeek();

        RaisePosition(42);

        Assert.Equal(0, sut.PositionSeconds);
    }

    [Fact]
    public async Task CommitSeek_SeeksToDraggedPositionAndResumesFollowingPlayer()
    {
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);
        sut.BeginSeek();
        sut.PositionSeconds = 90;

        sut.CommitSeek();
        RaisePosition(91);

        _player.Verify(p => p.Seek(TimeSpan.FromSeconds(90)), Times.Once);
        Assert.Equal(91, sut.PositionSeconds);
    }

    [Fact]
    public async Task CommitSeek_CalledTwice_SeeksOnlyOnce()
    {
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);
        sut.BeginSeek();
        sut.PositionSeconds = 10;

        sut.CommitSeek();
        sut.CommitSeek();

        _player.Verify(p => p.Seek(It.IsAny<TimeSpan>()), Times.Once);
    }

    [Fact]
    public void CommitSeek_WithoutTrack_DoesNotSeek()
    {
        var sut = CreateSut();
        sut.BeginSeek();

        sut.CommitSeek();

        _player.Verify(p => p.Seek(It.IsAny<TimeSpan>()), Times.Never);
    }

    // ---- Completion, errors and threading ----

    [Fact]
    public async Task PlaybackCompleted_ResetsPositionButKeepsTrack()
    {
        var sut = CreateSut();
        await sut.PlayFileAsync(FilePath);
        RaisePosition(124);

        _player.Raise(p => p.PlaybackCompleted += null, _player.Object, EventArgs.Empty);

        Assert.Equal(0, sut.PositionSeconds);
        Assert.True(sut.HasTrack);
    }

    [Fact]
    public void PlaybackError_ShowsErrorMessage()
    {
        var sut = CreateSut();

        _player.Raise(p => p.PlaybackError += null, _player.Object, new InvalidDataException("Bad frame"));

        Assert.Equal("Bad frame", sut.ErrorMessage);
    }

    [Fact]
    public void DeviceDisconnected_ShowsErrorMessage()
    {
        var sut = CreateSut();

        _player.Raise(p => p.DeviceDisconnected += null, _player.Object, EventArgs.Empty);

        Assert.False(string.IsNullOrEmpty(sut.ErrorMessage));
    }

    [Fact]
    public void PlayerEvents_AreMarshalledThroughTheDispatcher()
    {
        var dispatcher = new Mock<IUiDispatcher>();
        var sut = CreateSut(dispatcher.Object);

        RaisePosition(10);

        Assert.Equal(0, sut.PositionSeconds); // not executed until the dispatcher runs the action
        dispatcher.Verify(d => d.Post(It.IsAny<Action>()), Times.Once);
    }

    [Fact]
    public void Dispose_UnsubscribesFromPlayerEvents()
    {
        var sut = CreateSut();

        sut.Dispose();
        RaisePosition(10);

        Assert.Equal(0, sut.PositionSeconds);
    }

    // ---- Time formatting ----

    [Theory]
    [InlineData(0, "00:00:00")]
    [InlineData(5.9, "00:00:05")]
    [InlineData(65, "00:01:05")]
    [InlineData(3599, "00:59:59")]
    [InlineData(3600, "01:00:00")]
    [InlineData(3725, "01:02:05")]
    [InlineData(-3, "00:00:00")]
    [InlineData(360000, "100:00:00")]
    public void FormatTime_FormatsSecondsAsClockText(double seconds, string expected)
    {
        Assert.Equal(expected, PlayerViewModel.FormatTime(seconds));
    }
}
