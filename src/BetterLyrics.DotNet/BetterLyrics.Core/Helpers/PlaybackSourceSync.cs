using BetterLyrics.Core.Models.Settings;
using System.Collections.ObjectModel;

namespace BetterLyrics.Core.Helpers;

public static class PlaybackSourceSync
{
    public static void CopyAlbumArt(MediaSourceProviderInfo source, IEnumerable<MediaSourceProviderInfo> sources)
    {
        foreach (var target in sources)
        {
            if (ReferenceEquals(target, source)) continue;
            CopyInOrder(source.AlbumArtSearchProvidersInfo, target.AlbumArtSearchProvidersInfo,
                item => item.Provider, (from, to) => to.IsEnabled = from.IsEnabled);
        }
    }

    public static void CopyLyrics(MediaSourceProviderInfo source, IEnumerable<MediaSourceProviderInfo> sources)
    {
        foreach (var target in sources)
        {
            if (ReferenceEquals(target, source)) continue;
            target.LyricsSearchType = source.LyricsSearchType;
            target.MatchingThreshold = source.MatchingThreshold;
            CopyInOrder(source.LyricsSearchProvidersInfo, target.LyricsSearchProvidersInfo,
                item => item.Provider, (from, to) =>
                {
                    to.IsEnabled = from.IsEnabled;
                    to.IgnoreCacheWhenSearching = from.IgnoreCacheWhenSearching;
                    to.IsMatchingThresholdOverwritten = from.IsMatchingThresholdOverwritten;
                    to.MatchingThreshold = from.MatchingThreshold;
                });
        }
    }

    // Move existing items so each player retains its own settings and change subscriptions.
    // Unknown providers stay at the end in their original order.
    private static void CopyInOrder<T, TKey>(IEnumerable<T> source, ObservableCollection<T> target,
        Func<T, TKey> key, Action<T, T> copy)
    {
        var next = 0;
        foreach (var entry in source)
        {
            for (var i = next; i < target.Count; i++)
            {
                if (!EqualityComparer<TKey>.Default.Equals(key(entry), key(target[i]))) continue;
                copy(entry, target[i]);
                if (i != next) target.Move(i, next);
                next++;
                break;
            }
        }
    }
}
