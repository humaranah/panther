using System;
using Microsoft.UI.Xaml.Data;

namespace Panther.App.Windows.Converters;

/// <summary>Formats a volume in [0, 1] as a percentage for the thumb tooltip.</summary>
public sealed class VolumeToPercentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        $"{(value is double volume ? volume : 0):P0}";

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
