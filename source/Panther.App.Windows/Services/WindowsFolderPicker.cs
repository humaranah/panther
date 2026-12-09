using System;
using System.Threading.Tasks;
using Panther.Core.Services;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Panther.App.Windows.Services;

public sealed class WindowsFolderPicker : IFolderPicker
{
    public async Task<string?> PickFolderAsync()
    {
        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.MusicLibrary };
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(App.Current.MainWindow));

        return (await picker.PickSingleFolderAsync())?.Path;
    }
}
