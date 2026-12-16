using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Panther.App.Windows.Views.Controls;

/// <summary>The column titles of a list of songs. It has the columns of the rows in <see cref="SongRowTemplates"/>.</summary>
public sealed partial class SongListHeader : UserControl
{
    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(SongListHeader), new PropertyMetadata(false, OnIsCompactChanged));

    public SongListHeader() => InitializeComponent();

    /// <summary>Compact lists drop artist and album, with their gaps.</summary>
    public bool IsCompact
    {
        get => (bool)GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    private static void OnIsCompactChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) =>
        ((SongListHeader)sender).ApplyLayout();

    private void ApplyLayout()
    {
        var wide = !IsCompact;

        var columns = HeaderGrid.ColumnDefinitions;
        columns.Clear();
        columns.Add(new ColumnDefinition { Width = new GridLength(40) });
        columns.Add(new ColumnDefinition { Width = new GridLength(wide ? 3 : 1, GridUnitType.Star) });

        if (wide)
        {
            columns.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            columns.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        }

        columns.Add(new ColumnDefinition { Width = new GridLength(64) });

        ArtistHeader.Visibility = AlbumHeader.Visibility = wide ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetColumn(TimeHeader, wide ? 4 : 2);
    }
}
