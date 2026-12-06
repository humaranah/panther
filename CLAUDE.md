# Panther Music Player

Panther is a hi-fi audiophile music player focused on high-fidelity, bit-perfect (1:1) playback and support for multiple audio formats.

## Goals

- **Bit-perfect playback:** in exclusive mode with the volume at 100%, the decoded samples should reach the output device unaltered, with no resampling, channel mixing or other processing. The short fades that prevent clicks (on start, resume, seek, pause and stop) are an accepted exception. Changes to the audio pipeline must not compromise this.
- **Multiple formats:** WAV, FLAC and MP3 are implemented. ALAC and Ogg Vorbis have placeholder decoders that are not implemented yet.
- **Platforms:** development currently targets Windows (WinUI 3). Other platforms and operating systems are not ruled out, so keep platform-specific code out of the core libraries where possible.

## Architecture

- Project structure (with project references):
  - `Panther.App.Windows`: application entry point, with configuration, initialization and Views. References `Panther.Core.Audio` and `Panther.Infrastructure`.
  - `Panther.Core`: ViewModels, interfaces, domain classes and business logic. References `Panther.Core.Audio`.
  - `Panther.Core.Audio`: audio library components. References no other project.
  - `Panther.Infrastructure`: external service implementations and database management (SQLite). References `Panther.Core`.
- The Windows application uses WinUI 3 with the MVVM pattern.
- Use dependency injection to manage dependencies between layers and promote testability.
- Follow the SOLID principles and keep the design modular, so new features can be added without impacting existing code.

## Build and test

The native `miniaudio.dll` is only provided for win-x64, so build and test on Windows.

```powershell
dotnet restore panther.slnx
dotnet build panther.slnx -c Release --no-restore -p:PublishReadyToRun=false
dotnet test panther.slnx -c Release --no-build
```

To regenerate the native library, run `source/Panther.Core.Audio/native/build-win-x64.ps1`.

## Code Conventions

- Use C# 14 (.NET 10) language features and guidelines.
- Prefer records for immutable data structures with value semantics.
- Prefer collection expressions and LINQ for data manipulation.
- Prefer primary constructors for classes and records to reduce boilerplate.
- Prefer pattern matching and switch expressions for cleaner, more expressive code.
- Prefer async/await for I/O-bound operations.
- Prefer small, focused methods and classes where it makes sense.

## Mockups

- The view mockups are in the `mockups` folder, and the exported mockup images are in `mockups/export`.

## Features

- The user can load their music from the music folders set up in the configuration.
- The user can browse their music collection by Songs, Albums, Artists and Genres.
- The user can play music from their library or from any file (drag and drop would be nice to have).
- The user can create playlists by adding their favorite music from the library.

## Playback components

- Playback queue:
  - It should keep track of the playing and played tracks.
  - It should have a pointer to the position of the current track in the queue.
  - "Add to queue" should insert the track right after the current one.
  - When the user chooses to play a track, it should be inserted right after the current one and played immediately.
  - When shuffle mode is enabled, it should shuffle the tracks in the queue.
  - When shuffle mode is disabled, it should restore the original order of the whole queue and keep pointing to the current track.
  - A track added while shuffle mode is enabled should stay, in the restored order, right after the track that was current when it was added.
- Repeat modes: Off, One and All.
  - With "One", the current song is repeated when it ends, but the Next and Previous buttons still change tracks.
  - At both ends of the queue, the buttons behave with "One" as they do with "Off": Previous on the first track restarts it, and Next on the last track stops playback.
- Play/Pause button:
  - It should start or resume the song when it is stopped or paused.
  - It should pause the song when it is playing.
- Previous button:
  - It should go back to the previous song in the queue when the position is less than 2 seconds.
  - Otherwise, it should restart the current song.
  - On the first track of the queue, when the position is less than 2 seconds and repeat mode is "All", it should jump to the last track.
- Next button:
  - It should move to the next song in the queue if the current track is not the last one.
  - At the end of the queue, if repeat mode is "All", it should restart the queue. If repeat mode is "Off", it should stop playback.
  - At the end of the queue, if repeat mode is "All" and shuffle mode is enabled, it should shuffle all the tracks in the queue and start from the first one.
- Volume slider:
  - It controls the playback volume on a logarithmic scale.
- Playback slider:
  - It controls the playback position and moves smoothly with it (consider fractions of a second).
  - The user can drag it to change the position; the new position is applied when the mouse button is released.

## Testing

- Follow test-driven development (TDD), with unit tests for each layer of the application.
- Write unit tests with xUnit, using Moq to mock dependencies. The exception is `Panther.App.Windows.Tests`, which uses MSTest.
- Follow the AAA (Arrange, Act, Assert) pattern.
- Balance `[Fact]` and `[Theory]` to avoid repetition and improve coverage.
- For complex test data, prefer `[MemberData]` or `[ClassData]` over `[InlineData]`.
- Avoid overly complex test setups; test small units of functionality in isolation.
