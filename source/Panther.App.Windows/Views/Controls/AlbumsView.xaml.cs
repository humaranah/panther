using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Panther.Core.ViewModels;
using Windows.System;

namespace Panther.App.Windows.Views.Controls;

public sealed partial class AlbumsView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(nameof(ViewModel), typeof(AlbumsViewModel), typeof(AlbumsView), new PropertyMetadata(null, OnViewModelChanged));

    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(AlbumsView), new PropertyMetadata(false, OnIsCompactChanged));

    public AlbumsView() => InitializeComponent();

    public AlbumsViewModel? ViewModel
    {
        get => (AlbumsViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    /// <summary>Compact views show smaller covers, in the grid and in the header of the open album.</summary>
    public bool IsCompact
    {
        get => (bool)GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    private bool HasText(string? text) => !string.IsNullOrEmpty(text);

    private Visibility ShowIfText(string? text) => HasText(text) ? Visibility.Visible : Visibility.Collapsed;

    private static void OnViewModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((AlbumsView)sender).Bindings.Update();

        // Only the view that is on screen reads the albums, the first time it is shown.
        if (e.NewValue is AlbumsViewModel viewModel)
        {
            _ = viewModel.EnsureLoadedAsync();
        }
    }

    private static void OnIsCompactChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var view = (AlbumsView)sender;
        view.HeaderCover.Width = view.HeaderCover.Height = view.IsCompact ? 96 : 160;
        view.AlbumsGrid.ItemTemplate = (DataTemplate)view.Resources[view.IsCompact ? "CompactAlbumTile" : "WideAlbumTile"];

        // The songs of the open album have the columns of the song list.
        view.SongsHeader.IsCompact = view.IsCompact;
        view.AlbumSongsListView.ItemTemplate = (DataTemplate)view.Resources[view.IsCompact ? "CompactRow" : "WideRow"];
    }

    private void AlbumsGrid_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is AlbumRow row)
        {
            ViewModel?.OpenCommand.Execute(row);
        }
    }

    private void AlbumSongsListView_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e) =>
        Play((e.OriginalSource as FrameworkElement)?.DataContext as SongRow);

    private void AlbumSongsListView_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.Enter:
                Play(AlbumSongsListView.SelectedItem as SongRow);
                e.Handled = true;
                break;
            case VirtualKey.Escape:
                ViewModel?.CloseCommand.Execute(null);
                e.Handled = true;
                break;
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
