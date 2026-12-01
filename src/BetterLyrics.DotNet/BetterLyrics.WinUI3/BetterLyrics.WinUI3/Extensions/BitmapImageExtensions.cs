using BetterLyrics.Core.Helpers;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.IO;
using System.Threading.Tasks;

namespace BetterLyrics.WinUI3.Extensions
{
    public static class BitmapImageExtensions
    {
        public static BitmapImage AlbumArtPlaceholder() => new(new Uri(PathHelper.AlbumArtPlaceholderPath));

        public static async Task<BitmapImage> DecodeCoverAsync(byte[] bytes, int decodeHeight)
        {
            try
            {
                using var memory = new MemoryStream(bytes, writable: false);
                using var stream = memory.AsRandomAccessStream();
                var image = new BitmapImage { DecodePixelHeight = decodeHeight, DecodePixelType = DecodePixelType.Physical };
                await image.SetSourceAsync(stream);
                return image;
            }
            catch (Exception)
            {
                return AlbumArtPlaceholder();
            }
        }

        public static BitmapImage FromByteArray(byte[] bytes, int decodeHeight = 0)
        {
            if (bytes != null)
                try
                {
                    using (var ms = new MemoryStream(bytes))
                    {
                        using var stream = ms.AsRandomAccessStream();

                        var bitmapImage = new BitmapImage { DecodePixelHeight = decodeHeight, DecodePixelType = DecodePixelType.Physical };
                        bitmapImage.SetSource(stream);
                        return bitmapImage;
                    }
                }
                catch
                {
                }

            return AlbumArtPlaceholder();
        }
    }
}
