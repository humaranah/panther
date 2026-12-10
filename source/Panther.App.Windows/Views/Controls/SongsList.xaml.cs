using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Panther.Core.ViewModels;
using Windows.System;

namespace Panther.App.Windows.Views.Controls;

public sealed partial class SongsList : UserControl
{
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(nameof(ViewModel), typeof(SongsViewModel), typeof(SongsList), new PropertyMetadata(null, OnViewModelChanged));

    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(SongsList), new PropertyMetadata(false, OnIsCompactChanged));

    public SongsList() => InitializeComponent();

    public SongsViewModel? ViewModel
    {
        get => (SongsViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    /// <summary>Compact lists show title and time only, with the artist under the title.</summary>
    public bool IsCompact
    {
        get => (bool)GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    private bool HasText(string? text) => !string.IsNullOrEmpty(text);

    private static void OnViewModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var list = (SongsList)sender;
        list.Bindings.Update();

        if (e.OldValue is SongsViewModel old)
        {
            old.PropertyChanged -= list.OnViewModelPropertyChanged;
        }

        if (e.NewValue is SongsViewModel current)
        {
            current.PropertyChanged += list.OnViewModelPropertyChanged;
        }

        list.ShowSongs();

        // Only the list that is on screen reads the songs, the first time it is shown.
        if (e.NewValue is SongsViewModel viewModel)
        {
            _ = viewModel.EnsureLoadedAsync();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SongsViewModel.SongGroups))
        {
            ShowSongs();
        }
    }

    // The list shows the groups through a view of the source, which has to be asked for again when the source changes.
    private void ShowSongs()
    {
        var source = (CollectionViewSource)Resources["GroupedSongs"];
        source.Source = ViewModel?.SongGroups;
        SongsListView.ItemsSource = source.View;
    }

    private static void OnIsCompactChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) =>
        ((SongsList)sender).ApplyLayout();

    private void ApplyLayout()
    {
        var wide = !IsCompact;
        var resource = wide ? "WideRow" : "CompactRow";
        SongsListView.ItemTemplate = (DataTemplate)Resources[resource];

        // The header has the columns of the rows. The compact layout drops artist and album, with their gaps.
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

    private void SongsListView_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        Play((e.OriginalSource as FrameworkElement)?.DataContext as SongRow);
    }

    private void SongsListView_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            Play(SongsListView.SelectedItem as SongRow);
            e.Handled = true;
        }
    }

    private void Play(SongRow? row)
    {
        if (row is not null)
        {
            ViewModel?.PlayCommand.Execute(row);
        }
    }
}
