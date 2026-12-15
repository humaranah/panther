using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Panther.Core.Library;
using Panther.Core.ViewModels;

// Generic types declared outside this project that XAML receives. CsWinRT cannot discover them,
// so without these lines the trimmed (Release) app crashes when binding them.
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(ObservableCollection<MusicFolderItem>))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(AsyncRelayCommand<MusicFolder>))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(AsyncRelayCommand))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(AsyncRelayCommand<SongRow>))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(SongRow[]))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(IReadOnlyList<SongRow>))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(SongGroup))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(SongGroup[]))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(IReadOnlyList<SongGroup>))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(AsyncRelayCommand<AlbumRow>))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(RelayCommand))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(AlbumRow[]))]
[assembly: WinRT.GeneratedWinRTExposedExternalType(typeof(IReadOnlyList<AlbumRow>))]
