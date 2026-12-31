using BetterLyrics.Core.Helpers;

namespace BetterLyrics.Core.Constants;

public static class App
{
    public const string AppAuthor = "The BetterLyrics Contributors";

    public const string AutoStartupTaskId = "AutoStartup";
    public const string StoreId = "9p1wcd1p597r";

    public const string SloganCN = "曲拨心弦，词落云笺。";
    public const string SloganJP = "琴線に響くメロディ、雲箋に綴るフレーズ。";

    public const string SloganEN = "Strums the Heartstrings, Graces the Wordscapes.";

#if WINDOWS
    public static string AppName = PackageIdentityHelper.TryGetPackageName() switch
    {
        "DrivingGodJ.BetterLyricsLite" => "BetterLyrics Lite",
        "37412.BetterLyrics" => "BetterLyrics",
        null => "BetterLyrics Lite",
        _ => "BetterLyrics (Dev)"
    };
#else
    public static string AppName = "BetterLyrics";
#endif
}
