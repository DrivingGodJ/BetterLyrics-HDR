using BetterLyrics.Core.Helpers;
using BetterLyrics.WinUI3.Extensions;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;
using System;

namespace BetterLyrics.WinUI3.Converters;

public partial class ByteArrayToImageConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is byte[] bytes)
        {
            int.TryParse(parameter?.ToString(), out var height);
            if (height > 0) height = Math.Min(height, AlbumArtImageHelper.GetSize(bytes).Height);
            return BitmapImageExtensions.FromByteArray(bytes, height);
        }

        return new BitmapImage(new Uri(PathHelper.AlbumArtPlaceholderPath));
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}