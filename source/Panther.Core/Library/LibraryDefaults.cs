namespace Panther.Core.Library;

/// <summary>How a new library is set up.</summary>
/// <param name="MusicFolder">The user's music folder, or empty if the system has none.</param>
public sealed record LibraryDefaults(string MusicFolder);
