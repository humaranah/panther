namespace Panther.Core.Library;

public interface IArtworkStore
{
    /// <summary>
    /// Stores an encoded image and returns the path of its file. Identical images, such as the cover
    /// repeated in every track of an album, share one file.
    /// </summary>
    string Save(byte[] image);
}
