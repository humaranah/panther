using Panther.Core.Library;

namespace Panther.Core.Tests.Library;

public class AlbumIdentityTests
{
    private static readonly TrackTags Tags = new("Song")
    {
        Album = "Nine Lives",
        Artists = [new ArtistName("Performer"), new ArtistName("Guest")],
    };

    [Fact]
    public void From_AlbumArtistTag_UsesIt()
    {
        var tags = Tags with { AlbumArtists = [new ArtistName("Album Artist")], IsCompilation = true };

        Assert.Equal(new AlbumIdentity("Nine Lives", new ArtistName("Album Artist")), AlbumIdentity.From(tags));
    }

    [Fact]
    public void From_CompilationWithoutAlbumArtist_UsesVariousArtists()
    {
        var identity = AlbumIdentity.From(Tags with { IsCompilation = true });

        Assert.Equal(AlbumIdentity.VariousArtists, identity!.Artist!.Name);
    }

    [Fact]
    public void From_NoAlbumArtist_UsesTheFirstPerformer() =>
        Assert.Equal("Performer", AlbumIdentity.From(Tags)!.Artist!.Name);

    [Fact]
    public void From_NoArtistAtAll_HasNoArtist() =>
        Assert.Null(AlbumIdentity.From(Tags with { Artists = [] })!.Artist);

    [Fact]
    public void From_NoAlbum_ReturnsNull() => Assert.Null(AlbumIdentity.From(Tags with { Album = null }));
}
