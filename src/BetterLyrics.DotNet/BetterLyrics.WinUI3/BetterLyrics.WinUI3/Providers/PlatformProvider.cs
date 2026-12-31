using BetterLyrics.Core.Helpers;
using BetterLyrics.Core.Interfaces.Providers;
using CommunityToolkit.WinUI.Helpers;
using System;
using Windows.ApplicationModel;

namespace BetterLyrics.WinUI3.Providers;

/// <summary>
/// Singleton Provider
/// </summary>
public class PlatformProvider : IPlatformProvider
{
    public string AppVersion
    {
        get
        {
            if (PackageIdentityHelper.IsPackaged)
            {
                return Package.Current.Id.Version.ToFormattedString();
            }

            var version = typeof(PlatformProvider).Assembly.GetName().Version;
            return version is null
                ? "Unknown"
                : $"{version.Major}.{version.Minor}.{Math.Max(0, version.Build)}.{Math.Max(0, version.Revision)}";
        }
    }
}