using Microsoft.UI.Xaml;

namespace Panther.App.Windows.Views.Controls;

/// <summary>The templates of a song row, shared by every list of songs so they show the same columns.</summary>
public sealed partial class SongRowTemplates : ResourceDictionary
{
    public SongRowTemplates() => InitializeComponent();
}
