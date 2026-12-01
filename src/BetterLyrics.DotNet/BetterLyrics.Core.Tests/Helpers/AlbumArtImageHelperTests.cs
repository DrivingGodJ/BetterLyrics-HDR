using BetterLyrics.Core.Helpers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace BetterLyrics.Core.Tests.Helpers;

[TestClass]
public sealed class AlbumArtImageHelperTests
{
    [TestMethod]
    [DataRow(48, 1.0, 128)]
    [DataRow(870, 1.5, 1408)]
    [DataRow(2160, 2.0, 3000)]
    public void DisplayHeightAccountsForDpiAndSourceSize(int height, double scale, int expected)
    {
        Assert.AreEqual(expected, AlbumArtImageHelper.GetDecodeHeight(3000, height, scale));
    }

    [TestMethod]
    public void ReadsOriginalNonSquareDimensionsAndHandlesInvalidCover()
    {
        using var image = new Image<Rgba32>(1440, 900);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        var data = stream.ToArray();
        var size = AlbumArtImageHelper.GetSize(data);
        Assert.AreEqual(1440, size.Width);
        Assert.AreEqual(900, size.Height);
        Assert.AreSame(size, AlbumArtImageHelper.GetSize(data));
        Assert.AreEqual(0, AlbumArtImageHelper.GetSize([0, 1, 2]).Height);
    }
}
