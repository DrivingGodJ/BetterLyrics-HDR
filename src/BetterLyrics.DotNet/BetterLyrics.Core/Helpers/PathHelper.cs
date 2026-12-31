using BetterLyrics.Core.Constants;
using BetterLyrics.Core.Enums;

namespace BetterLyrics.Core.Helpers;

public static class PathHelper
{
    public static string UnpackagedBaseFolderPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BetterLyricsLite");

#if WINDOWS
    public static string LocalFolderPath => PackageIdentityHelper.IsPackaged
        ? Windows.Storage.ApplicationData.Current.LocalFolder.Path
        : Path.Combine(UnpackagedBaseFolderPath, "LocalState");

    public static string CacheFolderPath => PackageIdentityHelper.IsPackaged
        ? Windows.Storage.ApplicationData.Current.LocalCacheFolder.Path
        : Path.Combine(UnpackagedBaseFolderPath, "LocalCache");
#else
    private static string BaseDataFolderPath
    {
        get
        {
            if (OperatingSystem.IsBrowser())
            {
                return $"/data/{App.AppName}";
            }
            else
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), App.AppName);
            }
        }
    }
    public static string LocalFolderPath => Path.Combine(BaseDataFolderPath, "state");
    public static string CacheFolderPath => Path.Combine(BaseDataFolderPath, "cache");
#endif

    private static string AssetsFolderPath
    {
        get
        {
            return SystemHelper.CurrentFramework switch
            {
                SoftwareFramework.WinUI3 => Path.Combine("ms-appx:///", "Assets"),
                SoftwareFramework.Avalonia => Path.Combine("avares://BetterLyrics.Avalonia/", "Assets"),
                _ => throw new NotSupportedException("Unsupported framework type.")
            };
        }
    }

    public static string DocumentsFolderPath => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public static string SettingsDirectory => Path.Combine(LocalFolderPath, "settings");
    public static string SettingsFilePath => Path.Combine(SettingsDirectory, "settings.json");

    public static string AlbumArtPlaceholderPath => Path.Combine(AssetsFolderPath, "AlbumArtPlaceholder.png");

    public static string LogDirectory => Path.Combine(CacheFolderPath, "logs");
    public static string LogFilePattern => Path.Combine(LogDirectory, "log-.txt");

    public static string LyricsCacheDirectory => Path.Combine(CacheFolderPath, "lyrics");
    public static string AmllTtmlDbIndexPath => Path.Combine(LyricsCacheDirectory, "amll-ttml-db-index.jsonl");

    public static string AmllTtmlDbLastUpdatedPath =>
        Path.Combine(LyricsCacheDirectory, "amll-ttml-db-last-updated.txt");

    public static string AlbumArtCacheDirectory => Path.Combine(CacheFolderPath, "album-art");
    public static string LocalAlbumArtCacheDirectory => Path.Combine(AlbumArtCacheDirectory, "local");
    public static string iTunesAlbumArtCacheDirectory => Path.Combine(AlbumArtCacheDirectory, "itunes");
    public static string KugouAlbumArtCacheDirectory => Path.Combine(AlbumArtCacheDirectory, "kugou");
    public static string NeteaseAlbumArtCacheDirectory => Path.Combine(AlbumArtCacheDirectory, "netease");
    public static string LastFmAlbumArtCacheDirectory => Path.Combine(AlbumArtCacheDirectory, "lastfm");

    public static string PlayQueuePath => Path.Combine(LocalFolderPath, "play-queue.m3u");

    public static string PlayHistoryPath => Path.Combine(LocalFolderPath, "play-history.db");
    public static string FilesIndexPath => Path.Combine(LocalFolderPath, "files-index.db");
    public static string SongSearchMapPath => Path.Combine(LocalFolderPath, "song-search-map.db");
    public static string LyricsCachePath => Path.Combine(LyricsCacheDirectory, "lyrics-cache.db");

    public static string PlayHistoryLiteDbPath => Path.Combine(LocalFolderPath, "play-history.litedb");
    public static string FilesIndexLiteDbPath => Path.Combine(LocalFolderPath, "files-index.litedb");
    public static string SongSearchMapLiteDbPath => Path.Combine(LocalFolderPath, "song-search-map.litedb");
    public static string LyricsCacheLiteDbPath => Path.Combine(LyricsCacheDirectory, "lyrics-cache.litedb");
    public static string PlaybackStateLiteDbPath => Path.Combine(LocalFolderPath, "playback-state.litedb");

    public static string PluginsDirectory => Path.Combine(LocalFolderPath, "plugins");
    public static string PendingPluginsDirectory => Path.Combine(LocalFolderPath, "plugins-pending");


    public static void EnsureDirectories()
    {
#if WINDOWS
        if (!PackageIdentityHelper.IsPackaged)
        {
            MigrateLegacyMsixDataIfNeeded(
                LocalFolderPath,
                CacheFolderPath,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages"));
        }
#endif

        Directory.CreateDirectory(SettingsDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(LyricsCacheDirectory);

        Directory.CreateDirectory(LocalAlbumArtCacheDirectory);
        Directory.CreateDirectory(iTunesAlbumArtCacheDirectory);
        Directory.CreateDirectory(KugouAlbumArtCacheDirectory);
        Directory.CreateDirectory(NeteaseAlbumArtCacheDirectory);
        Directory.CreateDirectory(LastFmAlbumArtCacheDirectory);

        Directory.CreateDirectory(PluginsDirectory);
        Directory.CreateDirectory(PendingPluginsDirectory);
    }

    public static bool MigrateLegacyMsixDataIfNeeded(
        string targetLocalFolder,
        string targetCacheFolder,
        string packagesRootFolder)
    {
        var targetSettingsPath = Path.Combine(targetLocalFolder, "settings", "settings.json");
        if (File.Exists(targetSettingsPath)) return false;
        if (!Directory.Exists(packagesRootFolder)) return false;

        string[] candidates;
        try
        {
            candidates = Directory.GetDirectories(packagesRootFolder, "DrivingGodJ.BetterLyricsLite_*");
        }
        catch
        {
            return false;
        }

        var sourcePackage = candidates
            .Select(dir => new
            {
                Directory = dir,
                SettingsPath = Path.Combine(dir, "LocalState", "settings", "settings.json")
            })
            .Where(x => File.Exists(x.SettingsPath))
            .OrderByDescending(x => File.GetLastWriteTimeUtc(x.SettingsPath))
            .ThenByDescending(x => string.Equals(
                Path.GetFileName(x.Directory),
                "DrivingGodJ.BetterLyricsLite_d53kky4kpw8j0",
                StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault();

        if (sourcePackage is null) return false;

        var legacyLocalState = Path.Combine(sourcePackage.Directory, "LocalState");
        CopyDirectoryRecursive(legacyLocalState, targetLocalFolder);

        var legacyLyricsCache = Path.Combine(sourcePackage.Directory, "LocalCache", "lyrics");
        CopyDirectoryRecursive(legacyLyricsCache, Path.Combine(targetCacheFolder, "lyrics"));

        var legacyAlbumArtCache = Path.Combine(sourcePackage.Directory, "LocalCache", "album-art");
        CopyDirectoryRecursive(legacyAlbumArtCache, Path.Combine(targetCacheFolder, "album-art"));

        return true;
    }

    private static void CopyDirectoryRecursive(string sourceDir, string targetDir)
    {
        if (!Directory.Exists(sourceDir)) return;

        Directory.CreateDirectory(targetDir);

        foreach (var filePath in Directory.GetFiles(sourceDir))
        {
            var destPath = Path.Combine(targetDir, Path.GetFileName(filePath));
            if (File.Exists(destPath)) continue;

            try
            {
                File.Copy(filePath, destPath, overwrite: false);
            }
            catch
            {
                // Skip locked or inaccessible files so startup migration never fails.
            }
        }

        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            var destSubDir = Path.Combine(targetDir, Path.GetFileName(subDir));
            CopyDirectoryRecursive(subDir, destSubDir);
        }
    }
}