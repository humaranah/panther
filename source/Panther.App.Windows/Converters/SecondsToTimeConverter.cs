using System;
using Microsoft.UI.Xaml.Data;
using Panther.Core.ViewModels;

namespace Panther.App.Windows.Converters;

/// <summary>Formats a slider value in seconds as clock text (e.g. for the thumb tooltip).</summary>
public sealed class SecondsToTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        PlayerViewModel.FormatTime(value is double seconds ? seconds : 0);

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
