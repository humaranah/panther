namespace Panther.Core.Library;

/// <summary>What makes two tracks belong to the same album: its title and its artist.</summary>
public sealed record AlbumIdentity(string Title, ArtistName? Artist)
{
    public const string VariousArtists = "Various Artists";

    /// <summary>
    /// The album artist is the one tagged as such. Without that tag it is "Various Artists" for
    /// compilations, and the first performer otherwise. Returns null for tracks with no album.
    /// </summary>
    public static AlbumIdentity? From(TrackTags tags) => tags.Album is not { } album
        ? null
        : new AlbumIdentity(album, tags switch
        {
            { AlbumArtists: [var first, ..] } => first,
            { IsCompilation: true } => new ArtistName(VariousArtists),
            { Artists: [var first, ..] } => first,
            _ => null,
        });
}
