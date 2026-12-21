// 2025/6/23 by Zhe Fang

using BetterLyrics.Core.Enums;
using BetterLyrics.Core.Extensions;
using BetterLyrics.Core.Helpers;
using BetterLyrics.Core.Interfaces.Providers;
using BetterLyrics.Core.Interfaces.Services;
using BetterLyrics.Core.Messages.AppSettings;
using BetterLyrics.Core.Messages.LyricsWindow;
using BetterLyrics.Core.Messages.MediaLibrary;
using BetterLyrics.Core.Models.Memory;
using BetterLyrics.Core.Models.Settings;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;

namespace BetterLyrics.Core.Implementations.Services.GsmtcService;

/// <summary>
/// Singleton Service
/// </summary>
public class GsmtcService : GsmtcServiceBase,
    IRecipient<MediaSourceProviderEnabledChangedMessage>,
    IRecipient<LyricsWindowStateChangedMessage>
{
    private readonly IPlayHistoryService _playHistoryService;
    private readonly Timer _scrobbleTimer;

    private readonly IUniversalMemoryReaderProvider _memoryReader =
        Ioc.Default.GetRequiredService<IUniversalMemoryReaderProvider>();

    public GsmtcService(
    ISettingsService settingsService,
    IAlbumArtSearchService albumArtSearchService,
    ILyricsSearchService lyricsSearchService,
    IPlayHistoryService playHistoryService,
    IAppUIThreadProvider appUiThreadProvider,
    ILogger<GsmtcService> logger, IGlobalToastProvider globalToastProvider,
    IWindowManagerProvider windowManagerProvider)
        : base(settingsService, albumArtSearchService, lyricsSearchService,
            appUiThreadProvider, logger, globalToastProvider, windowManagerProvider)
    {
        _playHistoryService = playHistoryService;

        _scrobbleTimer = new Timer(ScrobbleTimerCallback, null, Timeout.Infinite, 1000);

        Initialize();
    }

    public void Receive(MediaSourceProviderEnabledChangedMessage message)
    {
        OnDesiredSessionChanged();
    }

    public void Receive(LyricsWindowStateChangedMessage message)
    {
        OnDesiredSessionChanged();
    }

    protected override void OnPlaybackStateApplied(bool isPlaying)
    {
        if (isPlaying)
        {
            _scrobbleTimer.Change(0, 1000);
        }
        else
        {
            _scrobbleTimer.Change(Timeout.Infinite, Timeout.Infinite);
        }
    }

    protected override void OnMediaPropertiesRefreshing(MediaSourceProviderInfo? providerInfo)
    {
        // 总是先停止 _memoryReader
        _memoryReader.OnProgressChanged -= UniversalMemoryReader_OnProgressChanged;
        _memoryReader.Stop();

        // 注册
        if (providerInfo?.IsMemoryReaderEnabled == true)
        {
            if (providerInfo.MemoryReaderConfig is MemoryReaderConfig config)
            {
                _memoryReader.Config = config;
                _memoryReader.Start();
                _memoryReader.OnProgressChanged += UniversalMemoryReader_OnProgressChanged;
            }
        }
    }

    protected override void OnCurrentIsPlayingChangedCore(bool value)
    {
        _windowManagerProvider.SetTaskbarProgressState(WindowType.NowPlayingWindow, value);
    }

    protected override void OnCurrentPositionChangedCore(TimeSpan value)
    {
        _windowManagerProvider.SetTaskbarProgressValue(WindowType.NowPlayingWindow, value.TotalSeconds / CurrentSongInfo.Duration);
    }

    protected override void OnCurrentMediaSourceProviderInfoChangedCore(MediaSourceProviderInfo? value)
    {
        foreach (var item in _settingsService.AppSettings.MediaSourceProvidersInfo)
        {
            item.IsFocused = item.Provider == value?.Provider;
        }
    }

    protected override IMediaSessionProvider? GetCurrentDesiredSession()
    {
        var enabledSessions = _mediaManagerProvider.CurrentMediaSessions
            .Where(x => IsMediaSourceEnabled(x.SessionId))
            .ToList();
        var validFocusedSession = GetValidFocusedSession();
        // 当前会话的 provider 实例可能因会话重建而失效，这里始终取媒体管理器中的实时实例，
        // 避免 _currentDesiredSession 指向已释放的旧对象。
        var currentDesiredSession = _currentDesiredSession is null
            ? null
            : enabledSessions.FirstOrDefault(x => x.SessionId == _currentDesiredSession.SessionId);

        // Priority 1: Playing sessions
        // 1.1 Valid focused session that is playing
        if (validFocusedSession?.PlaybackStatus == SessionPlaybackStatus.Playing)
        {
            return validFocusedSession;
        }
        // 1.2 Valid current desired session that is playing
        if (currentDesiredSession?.PlaybackStatus == SessionPlaybackStatus.Playing)
        {
            return currentDesiredSession;
        }
        // 1.3 Any other session that is playing
        var playingSession = enabledSessions.FirstOrDefault(x => x.PlaybackStatus == SessionPlaybackStatus.Playing);
        if (playingSession != null)
        {
            return playingSession;
        }

        // Priority 2: Paused sessions
        // 2.1 Valid focused session that is paused
        if (validFocusedSession != null)
        {
            return validFocusedSession;
        }
        // 2.2 Valid current desired session that is paused
        if (currentDesiredSession != null)
        {
            return currentDesiredSession;
        }

        // Priority 3: Fallback strategy
        // Return the first available session
        return enabledSessions.FirstOrDefault();
    }

    private IMediaSessionProvider? GetValidFocusedSession()
    {
        var focusedSession = _mediaManagerProvider.FocusedSession;
        if (focusedSession == null || !IsMediaSourceEnabled(focusedSession.SessionId))
        {
            return null;
        }

        if (PlayerIdHelper.IsBetterLyrics(focusedSession.SessionId) && !_windowManagerProvider.IsWindowFocused(WindowType.MusicGalleryWindow))
        {
            return null;
        }

        return focusedSession;
    }

    private void ScrobbleTimerCallback(object? state)
    {
        if (!IsScrobbled)
        {
            if (CurrentSongInfo != SongInfoExtensions.Placeholder)
            {
                _appUIThreadProvider.Execute(() =>
                {
                    if (IsScrobbled || !CurrentIsPlaying || !CanRecordPlayback) return;
                    ScrobbledDuration += TimeSpan.FromSeconds(1);
                    if (ScrobbledDuration >= TargetScrobbledDuration)
                    {
                        // 写入本地播放记录
                        var playHistoryItem = CurrentSongInfo.ToPlayHistoryItem(ScrobbledDuration.TotalMilliseconds);
                        if (playHistoryItem != null)
                        {
                            // 后台
                            _ = Task.Run(async () => { await _playHistoryService.AddLogAsync(playHistoryItem); });
                            _logger.LogInformation("ScrobbleTimer_Tick: {Title} scrobbled to local stat",
                                CurrentSongInfo.Title);
                        }

                        IsScrobbled = true;
                        ScrobbledDuration = TimeSpan.Zero;
                    }
                });
            }
        }
    }
}
