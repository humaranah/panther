# Panther

A music player just the way I like it.

Panther is a hi-fi audiophile music player focused on bit-perfect (1:1) playback and support for multiple audio formats. It currently targets Windows; other platforms and operating systems are not ruled out.

![Now Playing screen mockup](mockups/export/desktop/dark/now-playing.png)

*Design mockup, not a screenshot of the current app.*

## Status

Panther is in early development and is not ready for everyday use.

| Area | State |
| --- | --- |
| Audio engine | Playback, pause, seek and volume, with exclusive mode support |
| Formats | WAV, FLAC and MP3. ALAC and Ogg Vorbis are not implemented yet |
| Windows app | Navigation and page layouts; not yet connected to the audio engine |
| Library, playlists and settings | Planned |

## Planned features

- Load music from configurable folders.
- Browse the collection by songs, albums, artists and genres.
- Play from the library or from any file.
- Create playlists.
- Playback queue with shuffle and repeat modes (off, one and all).

## Bit-perfect playback

The goal is for decoded samples to reach the output device unaltered when using exclusive mode with the volume at 100%. Short fades are applied on start, resume, seek, pause and stop to prevent clicks.

By default, Panther tries exclusive mode and falls back to shared mode if the device cannot be opened that way. In shared mode, playback is not guaranteed to be bit-perfect.

## Getting started

### Requirements

- Windows 10 version 1809 (build 17763) or later, x64
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- To run the app, Visual Studio with WinUI application development tools

### Build and test

```powershell
git clone <repository-url>
cd panther
dotnet restore panther.slnx
dotnet build panther.slnx -c Release --no-restore -p:PublishReadyToRun=false
dotnet test panther.slnx -c Release --no-build
```

### Run

Open `panther.slnx` in Visual Studio, set `Panther.App.Windows` as the startup project, choose the `x64` platform and start it.

## Project structure

| Path | Contents |
| --- | --- |
| `source/Panther.App.Windows` | WinUI 3 application |
| `source/Panther.Core` | ViewModels and business logic |
| `source/Panther.Core.Audio` | Audio engine, built on [miniaudio](https://miniaud.io/) |
| `source/Panther.Infrastructure` | External services and persistence |
| `tests` | Test projects |
| `mockups` | [HTML mockups](mockups/README.md) and exported images |

## License

Panther is distributed under the [GNU General Public License v3.0](LICENSE). Third-party components are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
