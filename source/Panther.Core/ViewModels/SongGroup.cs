using System.Collections.ObjectModel;

namespace Panther.Core.ViewModels;

/// <summary>The songs that begin with the same letter, under the header the list shows for them.</summary>
public sealed class SongGroup(string key, IList<SongRow> rows) : ReadOnlyCollection<SongRow>(rows)
{
    /// <summary>The initial, in uppercase, or "#" for songs that do not begin with a letter.</summary>
    public string Key { get; } = key;
}
