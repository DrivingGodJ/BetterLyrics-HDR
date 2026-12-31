#if WINDOWS
using System.Runtime.InteropServices;
#endif

namespace BetterLyrics.Core.Helpers;

public static class PackageIdentityHelper
{
    private const int AppModelErrorNoPackage = 15700;

    private static readonly Lazy<bool> _isPackaged = new(DetectIsPackaged);

    public static bool IsPackaged => _isPackaged.Value;

    public static string? TryGetPackageName()
    {
#if WINDOWS
        if (!IsPackaged) return null;

        try
        {
            return Windows.ApplicationModel.Package.Current.Id.Name;
        }
        catch
        {
            return null;
        }
#else
        return null;
#endif
    }

    private static bool DetectIsPackaged()
    {
#if WINDOWS
        try
        {
            uint length = 0;
            var rc = GetCurrentPackageFullName(ref length, null);
            return rc != AppModelErrorNoPackage;
        }
        catch
        {
            return false;
        }
#else
        return false;
#endif
    }

#if WINDOWS
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, char[]? packageFullName);
#endif
}
