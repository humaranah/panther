using System;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Panther.App.Windows.Converters;

/// <summary>
/// Shows an image file as a thumbnail, or null when there is no file, so a placeholder underneath stays
/// visible. The image is decoded at the size of the thumbnail, so a list of large covers uses little memory.
/// </summary>
public sealed class PathToImageConverter : IValueConverter
{
    /// <summary>Decode size in pixels (width), enough for a sharp thumbnail at high display scaling.</summary>
    public int DecodePixelWidth { get; set; } = 96;

    public object? Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is not string { Length: > 0 } path || !Uri.TryCreate(path, UriKind.Absolute, out var uri))
        {
            return null;
        }

        return new BitmapImage { DecodePixelWidth = DecodePixelWidth, UriSource = uri };
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
