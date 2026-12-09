using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Panther.Core.ViewModels;

namespace Panther.App.Windows.Views.Pages;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; private set; } = null!;

    public SettingsPage() => InitializeComponent();

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is SettingsViewModel viewModel)
        {
            ViewModel = viewModel;
            Bindings.Update();
            await viewModel.LoadAsync();
        }
    }
}
