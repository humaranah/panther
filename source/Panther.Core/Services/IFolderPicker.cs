namespace Panther.Core.Services;

public interface IFolderPicker
{
    /// <summary>Asks the user for a folder. Returns null if they cancel.</summary>
    Task<string?> PickFolderAsync();
}
