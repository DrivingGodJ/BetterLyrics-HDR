using Microsoft.UI.Windowing;
using System;
using System.IO;

namespace BetterLyrics.WinUI3.Extensions;

public static class AppWindowExtensions
{
    extension(AppWindow appWindow)
    {
        public void SetIcons()
        {
            string icon = Path.Combine(AppContext.BaseDirectory, "Logo.ico");
            if (!File.Exists(icon)) return;
            appWindow.SetIcon(icon);
            appWindow.SetTaskbarIcon(icon);
            appWindow.SetTitleBarIcon(icon);
        }
    }
}