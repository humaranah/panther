using System;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using Panther.App.Windows.Views.Pages;
using Panther.Core.ViewModels;
using WinRT.Interop;

namespace Panther.App.Windows;

public sealed partial class MainWindow : Window
{
    private const double CompactPaneWidthThreshold = 600;
    private const string LibraryTagPrefix = "library:";
    private const int MinimumWindowWidth = 300;
    private const int MinimumWindowHeight = 300;

    private static readonly LibrarySection[] LibrarySections =
    [
        LibrarySection.Songs,
        LibrarySection.Albums,
        LibrarySection.Artists,
        LibrarySection.Genres
    ];

    private bool _isCompactNavigation;
    private bool _isSyncingSelection;

    private static readonly string[] SupportedExtensions = [".wav", ".flac", ".mp3"];

    public MainWindowViewModel ViewModel { get; }

    public PlayerViewModel Player => ViewModel.Player;

    public MainWindow(MainWindowViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        SetMinimumWindowSize(MinimumWindowWidth, MinimumWindowHeight);

        SizeChanged += (_, e) => UpdateNavigationPaneDisplayMode(e.Size.Width);

        NavigateToPage(ViewModel.CurrentPage);
    }

    private void SetMinimumWindowSize(int width, int height)
    {
        var hwnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);

        if (appWindow.Presenter is not OverlappedPresenter presenter)
            return;

        var scale = GetDpiForWindow(hwnd) / 96.0;
        presenter.PreferredMinimumWidth = (int)(width * scale);
        presenter.PreferredMinimumHeight = (int)(height * scale);
    }

    [DllImport("user32.dll")]
    private static extern int GetDpiForWindow(nint hWnd);

    private void NavigateToPage(ViewModelBase viewModel)
    {
        var pageType = viewModel switch
        {
            NowPlayingViewModel => typeof(NowPlayingPage),
            LibraryViewModel => typeof(LibraryPage),
            PlaylistsViewModel => typeof(PlaylistsPage),
            SettingsViewModel => typeof(SettingsPage),
            _ => throw new ArgumentOutOfRangeException(nameof(viewModel))
        };

        ContentFrame.Navigate(pageType, viewModel);
    }

    private void UpdateNavigationPaneDisplayMode(double width)
    {
        _isCompactNavigation = width < CompactPaneWidthThreshold;

        NavigationView.PaneDisplayMode = _isCompactNavigation
            ? NavigationViewPaneDisplayMode.LeftMinimal
            : NavigationViewPaneDisplayMode.Top;

        NavigationView.IsPaneToggleButtonVisible = _isCompactNavigation;

        LibraryNavItem.MenuItems.Clear();
        if (_isCompactNavigation)
        {
            foreach (var section in LibrarySections)
            {
                LibraryNavItem.MenuItems.Add(new NavigationViewItem
                {
                    Content = section.ToString(),
                    Tag = LibraryTagPrefix + section
                });
            }
        }

        SyncLibraryCompactState();
    }

    private void SyncLibraryCompactState()
    {
        if (ViewModel.CurrentPage is LibraryViewModel library)
            library.IsCompactLayout = _isCompactNavigation;
    }

    private void BackButton_Click(object sender, RoutedEventArgs e) => GoBack();

    // The back button of the mouse.
    private void RootGrid_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (e.GetCurrentPoint(RootGrid).Properties.IsXButton1Pressed && ViewModel.CanGoBack)
        {
            GoBack();
            e.Handled = true;
        }
    }

    private void GoBack()
    {
        var page = ViewModel.CurrentPage;
        ViewModel.GoBack();

        // The page can go back inside itself (an open album), which leaves the page as it is.
        if (ViewModel.CurrentPage == page)
        {
            return;
        }

        SelectNavigationItemOf(ViewModel.CurrentPage);
        NavigateToPage(ViewModel.CurrentPage);
        SyncLibraryCompactState();
    }

    // Shows the menu item of a page without navigating again, as the selection change handler would do.
    private void SelectNavigationItemOf(ViewModelBase page)
    {
        _isSyncingSelection = true;

        try
        {
            NavigationView.SelectedItem = page switch
            {
                NowPlayingViewModel => NowPlayingNavItem,
                LibraryViewModel => LibraryNavItem,
                PlaylistsViewModel => PlaylistsNavItem,
                SettingsViewModel => NavigationView.SettingsItem,
                _ => null
            };
        }
        finally
        {
            _isSyncingSelection = false;
        }
    }

    private void NavigationView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (_isSyncingSelection)
        {
            return;
        }

        if (args.IsSettingsSelected)
        {
            ViewModel.NavigateTo("settings");
        }
        else if (args.SelectedItem is NavigationViewItem { Tag: string tag })
        {
            if (tag.StartsWith(LibraryTagPrefix, StringComparison.Ordinal))
            {
                ViewModel.NavigateTo("library");
                if (ViewModel.CurrentPage is LibraryViewModel library &&
                    Enum.TryParse<LibrarySection>(tag[LibraryTagPrefix.Length..], out var section))
                {
                    library.SelectedSection = section;
                }
            }
            else
            {
                ViewModel.NavigateTo(tag);
            }
        }
        else
        {
            return;
        }

        NavigateToPage(ViewModel.CurrentPage);
        SyncLibraryCompactState();
    }

    /// <summary>Lets the user pick an audio file and plays it.</summary>
    public async Task PickAndPlayFileAsync()
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        foreach (var extension in SupportedExtensions)
        {
            picker.FileTypeFilter.Add(extension);
        }

        if (await picker.PickSingleFileAsync() is { } file)
        {
            await Player.PlayFileAsync(file.Path);
        }
    }

    private void RootGrid_DragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            e.DragUIOverride.Caption = "Play";
        }
    }

    private async void RootGrid_Drop(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }

        var items = await e.DataView.GetStorageItemsAsync();
        var file = items.OfType<StorageFile>().FirstOrDefault(IsSupportedAudioFile);
        if (file is not null)
        {
            await Player.PlayFileAsync(file.Path);
        }
    }

    private static bool IsSupportedAudioFile(StorageFile file) =>
        SupportedExtensions.Contains(file.FileType, StringComparer.OrdinalIgnoreCase);
}
