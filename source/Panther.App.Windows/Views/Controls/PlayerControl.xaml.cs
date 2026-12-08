using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Panther.Core.ViewModels;

namespace Panther.App.Windows.Views.Controls;

public sealed partial class PlayerControl : UserControl
{
    private const string PlayGlyph = "\uEE8C";
    private const string PauseGlyph = "\uED5A";
    private const string VolumeGlyph = "\uF109";
    private const string MutedGlyph = "\uF113";

    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(nameof(ViewModel), typeof(PlayerViewModel), typeof(PlayerControl), new PropertyMetadata(null));

    public PlayerControl()
    {
        InitializeComponent();

        // The slider marks pointer events as handled, so listen with handledEventsToo = true.
        // The new position is applied only when the user releases the slider.
        PositionSlider.AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => ViewModel?.BeginSeek()), true);
        PositionSlider.AddHandler(PointerReleasedEvent, new PointerEventHandler((_, _) => ViewModel?.CommitSeek()), true);
        PositionSlider.AddHandler(PointerCaptureLostEvent, new PointerEventHandler((_, _) => ViewModel?.CommitSeek()), true);
        PositionSlider.AddHandler(KeyDownEvent, new KeyEventHandler((_, _) => ViewModel?.BeginSeek()), true);
        PositionSlider.AddHandler(KeyUpEvent, new KeyEventHandler((_, _) => ViewModel?.CommitSeek()), true);
    }

    public PlayerViewModel? ViewModel
    {
        get => (PlayerViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    // The button shows the action it will perform, not the current state.
    private string GetPlayGlyph(bool isPlaying) => isPlaying ? PauseGlyph : PlayGlyph;

    private string GetVolumeGlyph(bool isMuted) => isMuted ? MutedGlyph : VolumeGlyph;

    private string GetMuteLabel(bool isMuted) => isMuted ? "Unmute" : "Mute";

    private string GetPlayLabel(bool isPlaying) => isPlaying ? "Pause" : "Play";

    // A playback error replaces the artist/album line until the next track starts.
    private string GetSubtitle(string? errorMessage, string? subtitle) =>
        string.IsNullOrEmpty(errorMessage) ? subtitle ?? string.Empty : errorMessage;
}
