using BetterLyrics.Core.Helpers;
using BetterLyrics.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Windows.ApplicationModel.Resources;
using System;
using System.IO;

namespace BetterLyrics.WinUI3.Services;

public class LocalizationService : ILocalizationService
{
    private readonly ILogger<LocalizationService> _logger;
    private readonly ResourceManager _resourceManager;
    private readonly ResourceMap _resourceMap;

    public LocalizationService(ILogger<LocalizationService> logger)
    {
        _logger = logger;
        _resourceManager = CreateResourceManager();
        _resourceMap = _resourceManager.MainResourceMap.GetSubtree("Resources");
    }

    private static ResourceManager CreateResourceManager()
    {
        if (!PackageIdentityHelper.IsPackaged)
        {
            var defaultPri = Path.Combine(AppContext.BaseDirectory, "resources.pri");
            if (File.Exists(defaultPri))
            {
                return new ResourceManager(defaultPri);
            }

            var appPri = Path.Combine(AppContext.BaseDirectory, "BetterLyrics.WinUI3.pri");
            if (File.Exists(appPri))
            {
                return new ResourceManager(appPri);
            }
        }

        return new ResourceManager();
    }

    public string GetLocalizedString(string id)
    {
        if (string.IsNullOrEmpty(id)) return string.Empty;

        try
        {
            var candidate = _resourceMap.TryGetValue(id);
            if (candidate != null)
            {
                return candidate.ValueAsString;
            }

            _logger.LogDebug("Localized string \"{ResourceId}\" was not found.", id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to read localized string \"{ResourceId}\".", id);
        }
        return string.Empty;
    }
}
