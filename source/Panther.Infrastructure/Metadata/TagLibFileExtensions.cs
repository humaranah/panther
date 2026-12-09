using TagLib;

namespace Panther.Infrastructure.Metadata;

/// <summary>Helpers shared by the TagLib-based readers.</summary>
internal static class TagLibFileExtensions
{
    public static string GetCodecName(this TagLib.File file) => file switch
    {
        TagLib.Flac.File => "FLAC",
        TagLib.Mpeg.AudioFile => "MP3",
        TagLib.Riff.File => "WAV",
        TagLib.Ogg.File => "Ogg Vorbis",
        _ => Path.GetExtension(file.Name).TrimStart('.').ToUpperInvariant(),
    };

    /// <summary>The front cover, or the first picture with data if there is no front cover.</summary>
    public static byte[]? GetCoverArt(this Tag tag)
    {
        var pictures = tag.Pictures;
        var cover = pictures.FirstOrDefault(p => p.Type == PictureType.FrontCover)
            ?? pictures.FirstOrDefault(p => p.Data.Count > 0);

        return cover is { Data.Count: > 0 } ? cover.Data.Data : null;
    }

    public static bool IsExpectedReadFailure(this Exception ex) =>
        ex is CorruptFileException or UnsupportedFormatException or IOException or UnauthorizedAccessException;
}
