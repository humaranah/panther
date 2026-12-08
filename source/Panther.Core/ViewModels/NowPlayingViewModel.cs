namespace Panther.Core.ViewModels;

/// <summary>The Now Playing page. It shows the same <see cref="PlayerViewModel"/> as the player bar.</summary>
public class NowPlayingViewModel(PlayerViewModel player) : ViewModelBase
{
    public PlayerViewModel Player { get; } = player;
}
