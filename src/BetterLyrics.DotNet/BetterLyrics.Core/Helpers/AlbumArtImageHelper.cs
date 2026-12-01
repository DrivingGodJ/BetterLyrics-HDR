using SixLabors.ImageSharp;
using System.Runtime.CompilerServices;

namespace BetterLyrics.Core.Helpers;

public static class AlbumArtImageHelper
{
    // Both dimensions in the flyout and the display decoder use the same header.
    // The entry is released with the original compressed cover bytes.
    private static readonly ConditionalWeakTable<byte[], Size> Sizes = new();
    public sealed record Size(int Width, int Height);

    public static Size GetSize(byte[] bytes) => Sizes.GetValue(bytes, data =>
    {
        try
        {
            var info = Image.Identify(data);
            return new(info.Width, info.Height);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
        {
            return new(0, 0);
        }
    });

    public static int GetDecodeHeight(int sourceHeight, double displayHeight, double rasterizationScale)
    {
        if (sourceHeight <= 0 || displayHeight <= 0 || rasterizationScale <= 0) return 0;
        // Round up to avoid decoding the same cover for each pixel of a window resize.
        return (int)Math.Min(sourceHeight, Math.Ceiling(displayHeight * rasterizationScale / 128) * 128);
    }
}
