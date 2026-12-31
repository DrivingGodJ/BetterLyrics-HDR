using BetterLyrics.Core.Interfaces.Providers;
using BetterLyrics.Core.Interfaces.Services;
using BetterLyrics.Core.Interfaces.ViewModels;
using BetterLyrics.Core.Models;
using BetterLyrics.Core.Models.Domain;
using BetterLyrics.Core.Models.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace BetterLyrics.Core.ViewModels;

/// <summary>
/// Transient ViewModel
/// </summary>
public partial class WindowSettingsControlViewModel : ObservableObject, ITransientViewModel
{
    private readonly ISettingsService _settingsService;
    private readonly IMonitorProvider _monitorProvider;
    private readonly IMonitorBindingService _monitorBindingService;
    private readonly IAppUIThreadProvider _appUiThreadProvider;

    private bool _isAttached;
    private LyricsWindowStatus? _boundStatus;
    private bool _isStatusSubscribed;
    private bool _isSyncingSelectedMonitor;

    public WindowSettingsControlViewModel(ISettingsService settingsService,
        IMonitorProvider monitorProvider, IMonitorBindingService monitorBindingService,
        IAppUIThreadProvider appUiThreadProvider)
    {
        _settingsService = settingsService;
        _monitorProvider = monitorProvider;
        _monitorBindingService = monitorBindingService;
        _appUiThreadProvider = appUiThreadProvider;

        ReloadMonitors(force: false);
    }

    [ObservableProperty] public partial LyricsWindowStatus? LyricsWindowStatus { get; set; }

    [ObservableProperty] public partial bool IsManaged { get; set; }

    [ObservableProperty] public partial MonitorInfo? SelectedMonitor { get; set; }

    public ObservableCollection<MonitorInfo> Monitors { get; } = [];

    public void Attach()
    {
        if (_isAttached) return;

        _monitorProvider.MonitorsChanged += MonitorProvider_MonitorsChanged;
        SubscribeStatus();
        _isAttached = true;
    }

    public void Detach()
    {
        if (!_isAttached) return;

        _monitorProvider.MonitorsChanged -= MonitorProvider_MonitorsChanged;
        UnsubscribeStatus();
        _isAttached = false;
    }

    /// <summary>
    /// 绑定窗口配置并监听显示器位置变化。
    /// </summary>
    public void SetLyricsWindowStatus(LyricsWindowStatus? status)
    {
        UnsubscribeStatus();

        LyricsWindowStatus = status;
        _boundStatus = status;
        SubscribeStatus();

        IsManaged = status != null && _settingsService.AppSettings.WindowBoundsRecords.Contains(status);
        SyncSelectedMonitor();
    }

    partial void OnSelectedMonitorChanged(MonitorInfo? value)
    {
        if (_isSyncingSelectedMonitor || value is null || _boundStatus is null) return;

        _monitorBindingService.BindToMonitor(_boundStatus, value);
    }

    private void SubscribeStatus()
    {
        if (_isStatusSubscribed || _boundStatus is null) return;

        _boundStatus.PropertyChanged += BoundStatus_PropertyChanged;
        _isStatusSubscribed = true;
    }

    private void UnsubscribeStatus()
    {
        if (!_isStatusSubscribed || _boundStatus is null) return;

        _boundStatus.PropertyChanged -= BoundStatus_PropertyChanged;
        _isStatusSubscribed = false;
    }

    private void BoundStatus_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LyricsWindowStatus.MonitorDeviceName)
            or nameof(LyricsWindowStatus.MonitorDevicePath)
            or nameof(LyricsWindowStatus.MonitorEdid))
        {
            SyncSelectedMonitor();
        }
    }

    private void SyncSelectedMonitor()
    {
        _isSyncingSelectedMonitor = true;
        try
        {
            var status = _boundStatus;
            if (status is null)
            {
                SelectedMonitor = null;
                return;
            }

            var resolved = _monitorProvider.ResolveMonitor(
                status.MonitorDevicePath,
                status.MonitorEdid,
                status.MonitorDeviceName);

            if (resolved is null)
            {
                SelectedMonitor = null;
                return;
            }

            var matched = Monitors.FirstOrDefault(m =>
                (!string.IsNullOrWhiteSpace(resolved.DevicePath) &&
                 string.Equals(m.DevicePath?.Trim(), resolved.DevicePath.Trim(), StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(resolved.EdidId) &&
                 string.Equals(m.EdidId?.Trim(), resolved.EdidId.Trim(), StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(resolved.GdiDeviceName) &&
                 string.Equals(m.GdiDeviceName?.Trim(), resolved.GdiDeviceName.Trim(), StringComparison.OrdinalIgnoreCase)));

            SelectedMonitor = matched;
        }
        finally
        {
            _isSyncingSelectedMonitor = false;
        }
    }

    private void MonitorProvider_MonitorsChanged(object? sender, EventArgs e)
    {
        // 等待系统显示拓扑更新完成
        _ = Task.Run(async () =>
        {
            await Task.Delay(500);
            _appUiThreadProvider.Execute(() => ReloadMonitors(force: true));
        });
    }

    public void RefreshMonitors() => ReloadMonitors(force: true);

    private void ReloadMonitors(bool force)
    {
        var monitors = force ? _monitorProvider.RefreshMonitors() : _monitorProvider.GetMonitors();

        // Avoid clearing the collection when nothing changed: clearing it makes the ComboBox
        // drop its selection even though the underlying binding is still valid.
        if (Monitors.Count == monitors.Count)
        {
            var isSame = true;
            for (var i = 0; i < monitors.Count; i++)
            {
                if (!string.Equals(Monitors[i].DevicePath, monitors[i].DevicePath,
                        StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(Monitors[i].GdiDeviceName, monitors[i].GdiDeviceName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    isSame = false;
                    break;
                }
            }

            if (isSame)
            {
                SyncSelectedMonitor();
                return;
            }
        }

        _isSyncingSelectedMonitor = true;
        try
        {
            Monitors.Clear();
            foreach (var monitor in monitors)
            {
                Monitors.Add(monitor);
            }
        }
        finally
        {
            _isSyncingSelectedMonitor = false;
        }

        SyncSelectedMonitor();

        // Do not rewrite the binding here. A monitor can be temporarily unavailable (for
        // example when the user switches to "PC screen only"), and silently rebinding the
        // window to the first monitor would destroy the user's configuration.
    }
}
