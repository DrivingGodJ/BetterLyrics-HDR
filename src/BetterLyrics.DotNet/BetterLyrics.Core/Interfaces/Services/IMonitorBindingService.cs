using BetterLyrics.Core.Models.Domain;
using BetterLyrics.Core.Models.Settings;

namespace BetterLyrics.Core.Interfaces.Services;

/// <summary>
/// Migrates and normalizes the monitor bindings of the lyrics windows so that they are stored
/// against a stable monitor identity (device path / EDID) instead of the GDI display name.
/// </summary>
public interface IMonitorBindingService
{
    /// <summary>
    /// Normalizes every lyrics window status. When <paramref name="fallbackDisconnectedToPrimary"/>
    /// is <c>false</c> (the default for runtime topology changes), unavailable monitors keep their
    /// previous binding so that they can be restored later. When <c>true</c> (used at startup),
    /// disconnected non-wallpaper windows fall back to the active primary monitor.
    /// </summary>
    void NormalizeAll(bool fallbackDisconnectedToPrimary = false);

    /// <summary>
    /// Normalizes a single lyrics window status. Returns <c>true</c> when the binding could be
    /// resolved against the current topology.
    /// </summary>
    bool Normalize(LyricsWindowStatus status);

    /// <summary>
    /// Explicitly binds a lyrics window status to the specified monitor and ensures its saved
    /// bounds fit inside that monitor's rectangle.
    /// </summary>
    void BindToMonitor(LyricsWindowStatus status, MonitorInfo monitor);

    /// <summary>
    /// Ensures a lyrics window status points to a connected monitor when the user explicitly
    /// opens it. Disconnected non-wallpaper bindings fall back to the active primary monitor.
    /// </summary>
    bool EnsureConnectedForUserOpen(LyricsWindowStatus status);
}
