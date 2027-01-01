using BetterLyrics.Core.Extensions;
using BetterLyrics.Core.Helpers;
using BetterLyrics.Core.Interfaces.Providers;
using BetterLyrics.Core.Interfaces.Services;
using BetterLyrics.Core.Models.Domain;
using BetterLyrics.Core.Models.Settings;
using Microsoft.Extensions.Logging;

namespace BetterLyrics.Core.Implementations.Services;

/// <summary>
/// Singleton Service
/// </summary>
public sealed class MonitorBindingService : IMonitorBindingService, IDisposable
{
    private readonly ISettingsService _settingsService;
    private readonly IMonitorProvider _monitorProvider;
    private readonly IAppUIThreadProvider _appUIThreadProvider;
    private readonly ILogger<MonitorBindingService> _logger;
    private readonly Debouncer _monitorsChangedDebouncer = new();

    public MonitorBindingService(
        ISettingsService settingsService,
        IMonitorProvider monitorProvider,
        IAppUIThreadProvider appUIThreadProvider,
        ILogger<MonitorBindingService> logger)
    {
        _settingsService = settingsService;
        _monitorProvider = monitorProvider;
        _appUIThreadProvider = appUIThreadProvider;
        _logger = logger;

        // Migrate settings written by older versions (only a GDI name was persisted) and refresh
        // the runtime GDI names of bindings that already have a stable device path.
        LogMonitorTopology();
        NormalizeAll(fallbackDisconnectedToPrimary: true);

        _monitorProvider.MonitorsChanged += MonitorProvider_MonitorsChanged;
    }

    private void LogMonitorTopology()
    {
        try
        {
            foreach (var monitor in _monitorProvider.GetMonitors())
            {
                _logger.LogInformation(
                    "Monitor detected: GDI={Gdi}, name={Name}, path={Path}, EDID={Edid}, active={Active}.",
                    monitor.GdiDeviceName, monitor.FriendlyName, monitor.DevicePath, monitor.EdidId,
                    monitor.IsActive);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to log the monitor topology.");
        }
    }

    public void NormalizeAll(bool fallbackDisconnectedToPrimary = false)
    {
        foreach (var status in _settingsService.AppSettings.WindowBoundsRecords)
        {
            if (!Normalize(status) && fallbackDisconnectedToPrimary)
            {
                EnsureConnectedForUserOpen(status);
            }
        }
    }

    public bool Normalize(LyricsWindowStatus status)
    {
        status.MonitorDeviceName ??= string.Empty;
        status.MonitorDevicePath ??= string.Empty;
        status.MonitorEdid = status.MonitorEdid?.Trim() ?? string.Empty;

        // Only use the saved bounds as a fallback for bindings written before a stable
        // identity existed. Otherwise a temporarily disconnected monitor could be confused
        // with another monitor that happens to have the same bounds.
        var hasStableIdentity =
            !string.IsNullOrEmpty(status.MonitorDevicePath) ||
            !string.IsNullOrEmpty(status.MonitorEdid);

        var monitor = _monitorProvider.ResolveMonitor(
            status.MonitorDevicePath,
            status.MonitorEdid,
            status.MonitorDeviceName,
            hasStableIdentity ? null : status.MonitorBounds);

        if (monitor is null) return false;

        // Keep an existing stable identity when DisplayConfig is temporarily unavailable and
        // the fallback monitor carries no device path.
        if (!string.IsNullOrEmpty(monitor.DevicePath)) status.MonitorDevicePath = monitor.DevicePath;
        if (!string.IsNullOrEmpty(monitor.EdidId)) status.MonitorEdid = monitor.EdidId.Trim();

        status.MonitorBounds = _monitorProvider.GetMonitorRectFromDeviceName(monitor.GdiDeviceName);
        status.MonitorDeviceName = monitor.GdiDeviceName;
        return true;
    }

    public void BindToMonitor(LyricsWindowStatus status, MonitorInfo monitor)
    {
        var previousMonitorBounds = status.MonitorBounds;
        var gdiDeviceName = monitor.GdiDeviceName ?? string.Empty;
        var targetRect = string.IsNullOrWhiteSpace(gdiDeviceName)
            ? AppRect.Empty
            : _monitorProvider.GetMonitorRectFromDeviceName(gdiDeviceName);

        status.MonitorDevicePath = monitor.DevicePath ?? string.Empty;
        status.MonitorEdid = monitor.EdidId?.Trim() ?? string.Empty;

        if (!targetRect.IsEmpty)
        {
            status.MonitorBounds = targetRect;
            status.WindowBounds = CalculateWindowBoundsForMonitor(status, previousMonitorBounds, targetRect);
        }

        // Update MonitorDeviceName last so message subscribers observe the updated bounds/path.
        status.MonitorDeviceName = gdiDeviceName;
    }

    public bool EnsureConnectedForUserOpen(LyricsWindowStatus status)
    {
        status.MonitorDeviceName ??= string.Empty;
        status.MonitorDevicePath ??= string.Empty;
        status.MonitorEdid = status.MonitorEdid?.Trim() ?? string.Empty;

        if (Normalize(status)) return true;

        // Keep wallpaper-bound windows tied to their configured display.
        if (!string.IsNullOrWhiteSpace(status.WallpaperEngineBindingPath)) return false;

        var (primaryGdi, _) = _monitorProvider.GetPrimaryMonitorInfo();
        var fallback = _monitorProvider.ResolveMonitor(null, null, primaryGdi)
                       ?? _monitorProvider.GetMonitors().FirstOrDefault()
                       ?? new MonitorInfo(primaryGdi, string.Empty, string.Empty, string.Empty, true);

        BindToMonitor(status, fallback);
        _logger.LogInformation(
            "Rebound lyrics window \"{Name}\" from disconnected monitor to {Gdi}.",
            status.Name, fallback.GdiDeviceName);
        return true;
    }

    private static AppRect CalculateWindowBoundsForMonitor(
        LyricsWindowStatus status,
        AppRect previousMonitorBounds,
        AppRect targetRect)
    {
        if (status.IsPinToTaskbar) return status.GetTaskbarDemoBounds();
        if (status.IsWorkArea) return status.GetAppBarBounds();

        var currentBounds = status.WindowBounds;
        if (!currentBounds.IsEmpty && currentBounds.IntersectsWith(targetRect))
        {
            return currentBounds;
        }

        var width = currentBounds.Width > 0 ? Math.Min(currentBounds.Width, targetRect.Width) : targetRect.Width / 2;
        var height = currentBounds.Height > 0 ? Math.Min(currentBounds.Height, targetRect.Height) : targetRect.Height / 2;

        double left;
        double top;
        if (!previousMonitorBounds.IsEmpty)
        {
            var relX = currentBounds.Left - previousMonitorBounds.Left;
            var relY = currentBounds.Top - previousMonitorBounds.Top;
            left = targetRect.Left + Math.Clamp(relX, 0, Math.Max(0, targetRect.Width - width));
            top = targetRect.Top + Math.Clamp(relY, 0, Math.Max(0, targetRect.Height - height));
        }
        else
        {
            left = targetRect.Left + (targetRect.Width - width) / 2;
            top = targetRect.Top + (targetRect.Height - height) / 2;
        }

        return new AppRect(left, top, width, height);
    }

    private void MonitorProvider_MonitorsChanged(object? sender, EventArgs e)
    {
        // Give Windows a moment to settle the new topology before resolving the bindings again.
        _ = _monitorsChangedDebouncer.RunAsync(async token =>
        {
            await Task.Delay(500, token);

            try
            {
                _appUIThreadProvider.Execute(() => NormalizeAll(fallbackDisconnectedToPrimary: false));
            }
            catch (InvalidOperationException)
            {
                // The dispatcher is not ready yet (very early startup); the next topology change
                // or the next window open resolves the binding again.
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to normalize monitor bindings after a display change.");
            }
        });
    }

    public void Dispose()
    {
        _monitorProvider.MonitorsChanged -= MonitorProvider_MonitorsChanged;
        _monitorsChangedDebouncer.Dispose();
    }
}
