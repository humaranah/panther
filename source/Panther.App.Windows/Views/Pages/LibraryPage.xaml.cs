using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Panther.Core.ViewModels;

namespace Panther.App.Windows.Views.Pages;

public sealed partial class LibraryPage : Page
{
    public LibraryViewModel? ViewModel { get; private set; }

    public LibraryPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is LibraryViewModel viewModel)
        {
            ViewModel = viewModel;
            Bindings.Update();

            // The view model lives longer than the page, so the page shows the section it had and follows its changes.
            ShowSelectedSection();
            viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);

        if (ViewModel is { } viewModel)
        {
            viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LibraryViewModel.SelectedSection))
        {
            ShowSelectedSection();
        }
    }

    // The tabs follow the order of LibrarySection.
    private void ShowSelectedSection()
    {
        if (ViewModel is { } viewModel)
        {
            SectionTabs.SelectedIndex = (int)viewModel.SelectedSection;
        }
    }

    private void SectionTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // The window needs to know the section shown, so the back button closes an album only if it is on screen.
        if (ViewModel is { } viewModel && SectionTabs.SelectedIndex >= 0)
        {
            viewModel.SelectedSection = (LibrarySection)SectionTabs.SelectedIndex;
        }
    }
}
