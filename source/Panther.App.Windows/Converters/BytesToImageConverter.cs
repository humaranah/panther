using System;
using System.IO;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Panther.App.Windows.Converters;

/// <summary>
/// Turns encoded image bytes (JPEG, PNG...) into an <see cref="ImageSource"/>, or null when there
/// is no image or it can't be decoded, so a placeholder underneath stays visible.
/// </summary>
public sealed class BytesToImageConverter : IValueConverter
{
    /// <summary>Decode size in pixels (width); keeps large embedded covers from using much memory.</summary>
    public int DecodePixelWidth { get; set; } = 192;

    public object? Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is not byte[] { Length: > 0 } bytes)
        {
            return null;
        }

        try
        {
            var image = new BitmapImage { DecodePixelWidth = DecodePixelWidth };
            using var stream = new MemoryStream(bytes);
            image.SetSource(stream.AsRandomAccessStream());
            return image;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
