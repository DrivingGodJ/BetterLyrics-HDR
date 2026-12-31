using BetterLyrics.Core.Enums;
using BetterLyrics.Core.Interfaces.Services;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml.Data;
using Microsoft.Windows.ApplicationModel.Resources;
using System;

namespace BetterLyrics.WinUI3.Converters;

public partial class LyricsTrackTypeToNameConverter : IValueConverter
{
    private static readonly Lazy<ResourceLoader> _resourceLoader = new(() => new ResourceLoader());

    private static string GetLocalized(string key)
    {
        var localizationService = Ioc.Default.GetService<ILocalizationService>();
        if (localizationService is not null)
        {
            var value = localizationService.GetLocalizedString(key);
            if (!string.IsNullOrEmpty(value)) return value;
        }

        return _resourceLoader.Value.GetString(key);
    }

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is LyricsTrackType trackType)
        {
            return trackType switch
            {
                LyricsTrackType.Original => GetLocalized("LyricsTrackTypeOriginal"),
                LyricsTrackType.Transliteration => GetLocalized("LyricsTrackTypeTransliteration"),
                LyricsTrackType.Translation => GetLocalized("LyricsTrackTypeTranslation"),
                _ => GetLocalized("LyricsTrackTypeOriginal")
            };
        }

        return GetLocalized("LyricsTrackTypeOriginal");
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
