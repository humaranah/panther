using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Panther.App.Windows.Services;
using Panther.Core.Audio;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Services;
using Panther.Core.ViewModels;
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
    }

    private static IServiceProvider ConfigureServices() => new ServiceCollection()
        .AddSingleton<PlaybackSettings>()
        .AddSingleton<IAudioDecoderFactory, AudioDecoderFactory>()
        .AddSingleton<IAudioDeviceFactory, MiniAudioDeviceFactory>()
        .AddSingleton<IAudioPlayer, AudioPlayer>()
        .AddSingleton<ITrackMetadataReader, TagLibTrackMetadataReader>()
        // Resolved lazily from OnLaunched, so GetForCurrentThread() returns the UI thread's queue.
        .AddSingleton<IUiDispatcher>(_ => new DispatcherQueueDispatcher(DispatcherQueue.GetForCurrentThread()))
        .AddSingleton<PlayerViewModel>()
        .AddSingleton<MainWindowViewModel>()
        .AddSingleton<MainWindow>()
        .BuildServiceProvider();
}
