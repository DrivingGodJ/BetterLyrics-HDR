using BetterLyrics.Core.Enums;
using BetterLyrics.Core.Helpers;
using BetterLyrics.Core.Models.Settings;

namespace BetterLyrics.Core.Tests.Helpers;

[TestClass]
public sealed class LitePlaybackTests
{
    [TestMethod]
    public void DuplicateMetadataUsesCoverContentAndIncludesSongIdentity()
    {
        var first = new MediaSnapshot("qq", "title", "artist", "album", "123", null, [5, 8]);
        Assert.IsTrue(first.Matches(first with { Cover = [5, 8] }));
        Assert.IsFalse(first.Matches(first with { Cover = [5, 9] }));
        Assert.IsFalse(first.Matches(first with { TrackId = "124" }));
        Assert.IsFalse(first.Matches(first with { SessionId = "other" }));
        Assert.IsFalse(first.Matches(first with { FileName = "file" }));
        Assert.IsFalse(first.Matches(first with { Artist = "new artist" }));
        Assert.IsFalse(first.Matches(first with { Cover = null }));
    }

    [TestMethod]
    [DataRow(220, 217, 4)]
    [DataRow(30, 27, 2)]
    [DataRow(8, 7, 1)]
    [DataRow(0, 73, 0)]
    public void SparseLoopIsCountedOnce(int length, int previous, int current)
    {
        var tracker = new PlaybackPositionTracker();
        var duration = TimeSpan.FromSeconds(length);
        Assert.IsFalse(tracker.Update(TimeSpan.FromSeconds(previous), duration));
        Assert.IsTrue(tracker.Update(TimeSpan.FromSeconds(current), duration));
        Assert.IsFalse(tracker.Update(TimeSpan.Zero, duration));
        Assert.IsFalse(tracker.Update(TimeSpan.Zero, duration));
    }

    [TestMethod]
    public void SeekingAndChangingTracksDoNotCountAsLoops()
    {
        var tracker = new PlaybackPositionTracker();
        bool Step(double seconds) => tracker.Update(TimeSpan.FromSeconds(seconds), TimeSpan.FromMinutes(3));
        Assert.IsFalse(Step(85));
        Assert.IsFalse(Step(0));
        Assert.IsFalse(Step(5.1));
        Assert.IsFalse(Step(4.9));
        Assert.IsFalse(Step(179));
        tracker.Reset();
        Assert.IsFalse(Step(0));
    }

    [TestMethod]
    public void SyncCopiesOnlySelectedSearchSettingsAndKeepsIndependentObjects()
    {
        var source = new MediaSourceProviderInfo("player-a")
        {
            MatchingThreshold = 82, LyricsSearchType = LyricsSearchType.BestMatch, TargetAlbumArtSize = 1024
        };
        var target = new MediaSourceProviderInfo("player-b", false) { PositionOffset = 315, TargetAlbumArtSize = 512 };
        source.LyricsSearchProvidersInfo.Move(1, 0);
        var lyrics = source.LyricsSearchProvidersInfo[0];
        lyrics.IgnoreCacheWhenSearching = true;
        lyrics.IsMatchingThresholdOverwritten = true;
        lyrics.MatchingThreshold = 93;
        lyrics.IsEnabled = false;
        source.AlbumArtSearchProvidersInfo.Move(1, 0);
        source.AlbumArtSearchProvidersInfo[0].IsEnabled = false;
        var original = target.AlbumArtSearchProvidersInfo[0];
        PlaybackSourceSync.CopyLyrics(source, [source, target]);
        Assert.AreSame(original, target.AlbumArtSearchProvidersInfo[0]);
        Assert.AreEqual(82, target.MatchingThreshold);
        Assert.AreEqual(LyricsSearchType.BestMatch, target.LyricsSearchType);
        var copy = target.LyricsSearchProvidersInfo[0];
        Assert.AreEqual(lyrics.Provider, copy.Provider);
        Assert.AreNotSame(lyrics, copy);
        Assert.IsTrue(copy.IgnoreCacheWhenSearching && copy.IsMatchingThresholdOverwritten);
        Assert.AreEqual(93, copy.MatchingThreshold);
        Assert.IsFalse(copy.IsEnabled);
        copy.IsEnabled = true;
        PlaybackSourceSync.CopyAlbumArt(source, [source, target]);
        Assert.IsTrue(copy.IsEnabled);
        Assert.IsFalse(lyrics.IsEnabled);
        Assert.IsFalse(target.AlbumArtSearchProvidersInfo[0].IsEnabled);
        Assert.AreEqual(source.AlbumArtSearchProvidersInfo[0].Provider, target.AlbumArtSearchProvidersInfo[0].Provider);
        Assert.AreNotSame(source.AlbumArtSearchProvidersInfo[0], target.AlbumArtSearchProvidersInfo[0]);
        Assert.AreEqual(512, target.TargetAlbumArtSize);
        Assert.AreEqual(315, target.PositionOffset);
        Assert.IsFalse(target.IsEnabled);
    }

    [TestMethod]
    public void BloomFollowsEachWindowAndPreservesDisabledPreference()
    {
        var settings = new LyricsEffectSettings { IsLyricsHdrGlowEnabled = true, IsLyricsHdrBloomEnabled = false };
        var copy = (LyricsEffectSettings)settings.Clone();
        Assert.IsTrue(copy.IsLyricsHdrGlowEnabled);
        Assert.IsFalse(copy.IsLyricsHdrBloomEnabled);
        copy.IsLyricsHdrBloomEnabled = true;
        Assert.IsFalse(settings.IsLyricsHdrBloomEnabled);
    }

    [TestMethod]
    public void CoverFormatUsesSignature()
    {
        Assert.AreEqual(".jpg", FileHelper.GetImageFileExtension([255, 216, 255, 224]));
        Assert.AreEqual(".png", FileHelper.GetImageFileExtension([137, 80, 78, 71, 13, 10, 26, 10]));
        Assert.AreEqual(".webp", FileHelper.GetImageFileExtension("RIFF----WEBP"u8));
        Assert.AreEqual(".gif", FileHelper.GetImageFileExtension("GIF89a"u8));
        Assert.AreEqual(".img", FileHelper.GetImageFileExtension("RIFF"u8));
        Assert.AreEqual(".img", FileHelper.GetImageFileExtension([]));
    }
}
