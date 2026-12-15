using System;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Panther.App.Windows.Services;
using Panther.Core.Audio;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Library;
using Panther.Core.Services;
using Panther.Core.ViewModels;
using Panther.Infrastructure.Library;
using Panther.Infrastructure.Metadata;

namespace Panther.App.Windows;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
        Services = ConfigureServices();
    }

    public new static App Current => (App)Application.Current;

    public IServiceProvider Services { get; }

    public MainWindow MainWindow => (MainWindow)_window!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = Services.GetRequiredService<MainWindow>();
        _window.Activate();

        // Runs in the background and reports its own errors in Settings.
        _ = Services.GetRequiredService<SettingsViewModel>().InitializeAsync();
    }

    // In the packaged app, Windows redirects this folder to the package's own storage.
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Panther");

    private static IServiceProvider ConfigureServices() => new ServiceCollection()
        .AddSingleton<PlaybackSettings>()
        .AddSingleton<IAudioDecoderFactory, AudioDecoderFactory>()
        .AddSingleton<IAudioDeviceFactory, MiniAudioDeviceFactory>()
        .AddSingleton<IAudioPlayer, AudioPlayer>()
        .AddSingleton<ITrackMetadataReader, TagLibTrackMetadataReader>()
        // Resolved lazily from OnLaunched, so GetForCurrentThread() returns the UI thread's queue.
        .AddSingleton<IUiDispatcher>(_ => new DispatcherQueueDispatcher(DispatcherQueue.GetForCurrentThread()))
        .AddSingleton(_ => new LibraryDatabase(Path.Combine(DataDirectory, "library.db")))
        .AddSingleton<IArtworkStore>(_ => new FileArtworkStore(Path.Combine(DataDirectory, "artwork")))
        .AddSingleton<IMusicFolderStore, SqliteMusicFolderStore>()
        .AddSingleton<ILibraryIndex, SqliteLibraryIndex>()
        .AddSingleton<ILibraryCatalog, SqliteLibraryCatalog>()
        .AddSingleton<IMusicFileSource, LocalMusicFileSource>()
        .AddSingleton<ILocalTrackReader, TagLibLocalTrackReader>()
        .AddSingleton<ILibraryScanner, LibraryScanner>()
        .AddSingleton<IFolderPicker, WindowsFolderPicker>()
        .AddSingleton(TimeProvider.System)
        .AddSingleton(new LibraryDefaults(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)))
        .AddSingleton<PlayerViewModel>()
        .AddSingleton<SettingsViewModel>()
        .AddSingleton<SongsViewModel>()
        .AddSingleton<AlbumsViewModel>()
        .AddSingleton<LibraryViewModel>()
        .AddSingleton<MainWindowViewModel>()
        .AddSingleton<MainWindow>()
        .BuildServiceProvider();
}
