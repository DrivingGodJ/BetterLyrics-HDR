using BetterLyrics.Core.Helpers;
using Microsoft.UI.Xaml.Data;
using System;

namespace BetterLyrics.WinUI3.Converters;

public partial class ByteArrayToImageSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is byte[] byteArray)
        {
            var size = AlbumArtImageHelper.GetSize(byteArray);
            if (size.Width == 0) return "";
            string param = parameter?.ToString() ?? "";

            if (param.Equals("Width", StringComparison.OrdinalIgnoreCase))
                return size.Width.ToString();

            if (param.Equals("Height", StringComparison.OrdinalIgnoreCase))
                return size.Height.ToString();
        }

        return "";
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
