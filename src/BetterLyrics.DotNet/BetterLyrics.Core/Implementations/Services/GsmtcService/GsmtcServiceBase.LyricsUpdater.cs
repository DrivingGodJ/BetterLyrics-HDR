using BetterLyrics.Core.Extensions;
using BetterLyrics.Core.Helpers;
using BetterLyrics.Core.Interfaces.Services;
using BetterLyrics.Core.Messages.Playback;
using BetterLyrics.Core.Interfaces.Providers;
using BetterLyrics.Core.Models;
using BetterLyrics.Core.Models.Entities;
using BetterLyrics.Core.Models.Lyrics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using LyricsContentParser = BetterLyrics.Core.Helpers.Lyrics.ContentParser.LyricsContentParser;

namespace BetterLyrics.Core.Implementations.Services.GsmtcService;

public abstract partial class GsmtcServiceBase : IGsmtcService
{
    private readonly Debouncer _lyricsDebouncer = new();
    private readonly Debouncer _lyricsPresentationDebouncer = new();
    private long _lyricsRequest;
    private bool _waitingForSongInfo;
    private string? _lyricsSourceId;
    private (string? Id, string? Title, string? Artist, string? Album) _lyricsTrack;

    /// <summary>
    /// 标记本次 <see cref="CurrentLyricsData"/> 变更是否只是译文（翻译 / 音译）的显示变化
    /// </summary>
    private bool _isPresentationUpdate;

    [ObservableProperty]
    public partial LyricsData? CurrentLyricsData { get; private set; }

    partial void OnCurrentLyricsDataChanged(LyricsData? value) =>
        SendMessage(new CurrentLyricsDataChangedMessage(value, _isPresentationUpdate));

    [ObservableProperty] public partial LyricsCacheItem? CurrentLyricsSearchResult { get; private set; }

    private void ObserveLyricsSource(string? sourceId)
    {
        if (string.Equals(sourceId, _lyricsSourceId, StringComparison.Ordinal)) return;
        _lyricsSourceId = sourceId;
        _lyricsTrack = default;
        InvalidateLyricsForTrack();
    }

    private void ObserveLyricsTrack(IMediaSessionProvider session)
    {
        var trackId = GetTrackId(session);
        var current = _lyricsTrack;
        // A provider ID identifies the song even if the player edits its title or artwork.
        // Without an ID, only conflicts between known values imply a different recording.
        var changed = !string.IsNullOrWhiteSpace(current.Id) && !string.IsNullOrWhiteSpace(trackId)
            ? DifferentKnownValue(current.Id, trackId)
            : DifferentKnownValue(current.Title, session.Title) ||
              DifferentKnownValue(current.Artist, session.Artist) ||
              DifferentKnownValue(current.Album, session.Album);
        if (changed)
        {
            current = default;
            InvalidateLyricsForTrack();
        }

        _lyricsTrack = (KeepKnown(trackId, current.Id), KeepKnown(session.Title, current.Title),
            KeepKnown(session.Artist, current.Artist), KeepKnown(session.Album, current.Album));
    }

    private static bool DifferentKnownValue(string? first, string? second) =>
        !string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(second) &&
        !string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string? KeepKnown(string? value, string? fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;

    private void InvalidateLyricsForTrack()
    {
        ++_lyricsRequest;
        _albumArtDebouncer.Cancel();
        _lxMusicAlbumArtBytes = null;
        _lyricsDebouncer.Cancel();
        _lyricsPresentationDebouncer.Cancel();
        _waitingForSongInfo = true;
        CurrentLyricsSearchResult = null;
        CurrentLyricsData = _lyricsSourceId == null
            ? LyricsDataExtensions.NotFoundPlaceholder
            : LyricsData.GetLoadingPlaceholder(showStatus: false);
    }

    public void UpdateLyrics()
    {
        _appUIThreadProvider.Execute(() =>
        {
            if (_waitingForSongInfo) return;

            var request = ++_lyricsRequest;
            var song = CurrentSongInfo;
            _ = _lyricsDebouncer.RunAsync(token => RefreshLyricsAsync(song, request, token));
        });
    }

    public void UpdateLyricsPresentation()
    {
        _appUIThreadProvider.Execute(() =>
        {
            if (_waitingForSongInfo) return;
            var searchResult = CurrentLyricsSearchResult;
            if (searchResult == null)
            {
                UpdateLyrics();
                return;
            }

            var request = _lyricsRequest;
            _ = _lyricsPresentationDebouncer.RunAsync(async token =>
            {
                var lyricsParser = new LyricsContentParser();
                var lyricsData = await Task.Run(() => lyricsParser.Parse(searchResult, token), token);

                await _appUIThreadProvider.RunAsync(() =>
                {
                    if (token.IsCancellationRequested || request != _lyricsRequest ||
                        !ReferenceEquals(CurrentLyricsSearchResult, searchResult)) return;

                    _isPresentationUpdate = true;
                    try
                    {
                        CurrentLyricsData = lyricsData;
                    }
                    finally
                    {
                        _isPresentationUpdate = false;
                    }
                });
            });
        });
    }

    private async Task RefreshLyricsAsync(SongInfo song, long request, CancellationToken token)
    {
        LyricsCacheItem? searchResult = null;
        LyricsData? lyricsData = null;

        if (song != SongInfoExtensions.Placeholder)
        {
            var query = (SongInfo)song.Clone();
            var searchType = CurrentMediaSourceProviderInfo?.LyricsSearchType;
            var maxRetries = _settingsService.AppSettings.GeneralSettings.MaxAutoRetryCount;

            for (var attempt = 1; attempt <= maxRetries; attempt++)
            {
                var currentAttempt = attempt;
                var isCurrent = false;
                await _appUIThreadProvider.RunAsync(() =>
                {
                    isCurrent = request == _lyricsRequest && !token.IsCancellationRequested;
                    if (!isCurrent) return;
                    CurrentLyricsSearchResult = null;
                    CurrentLyricsData = LyricsData.GetLoadingPlaceholder(currentAttempt, maxRetries);
                });
                if (!isCurrent) return;

                try
                {
                    searchResult = await Task.Run(
                        () => _lyrcsSearchService.SearchSmartlyAsync(query, searchType, token), token);
                    break;
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Lyrics search attempt {Attempt}/{MaxRetries} failed for {Title} - {Artist}.",
                        attempt, maxRetries, query.Title, query.Artist);

                    if (attempt == maxRetries) break;
                    await Task.Delay((attempt * 2 - 1) * 1000, token);
                }
            }

            if (searchResult != null)
            {
                var lyricsParser = new LyricsContentParser();
                lyricsData = await Task.Run(() => lyricsParser.Parse(searchResult, token), token);
            }
        }

        await _appUIThreadProvider.RunAsync(() =>
        {
            if (request != _lyricsRequest || token.IsCancellationRequested) return;
            CurrentLyricsSearchResult = searchResult;
            CurrentLyricsData = lyricsData ?? LyricsDataExtensions.NotFoundPlaceholder;
        });
    }
}
