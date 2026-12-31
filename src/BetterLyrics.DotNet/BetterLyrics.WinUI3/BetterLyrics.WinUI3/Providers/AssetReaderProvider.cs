using BetterLyrics.Core.Interfaces.Providers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace BetterLyrics.WinUI3.Providers;

/// <summary>
/// Singleton Provider
/// </summary>
public class AssetReaderProvider : IAssetReaderProvider
{
    private static string ResolveAssetFilePath(string assetFilename)
    {
        if (string.IsNullOrWhiteSpace(assetFilename))
        {
            throw new ArgumentException("Filename cannot be null or whitespace", nameof(assetFilename));
        }

        string relativePath;
        if (Uri.TryCreate(assetFilename, UriKind.Absolute, out var uri) &&
            string.Equals(uri.Scheme, "ms-appx", StringComparison.OrdinalIgnoreCase))
        {
            relativePath = uri.AbsolutePath;
        }
        else
        {
            relativePath = assetFilename;
        }

        relativePath = relativePath.Replace('\\', '/').TrimStart('/');

        if (!relativePath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
        {
            relativePath = $"Assets/{relativePath}";
        }

        return Path.Combine(AppContext.BaseDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    public Task<Stream> GetAssetStreamAsync(string assetFilename)
    {
        var fullPath = ResolveAssetFilePath(assetFilename);
        Stream stream = File.OpenRead(fullPath);
        return Task.FromResult(stream);
    }

    public async Task<List<string>> ReadAllLinesAsync(string assetFilename)
    {
        var fullPath = ResolveAssetFilePath(assetFilename);
        var lines = await File.ReadAllLinesAsync(fullPath);
        return [.. lines];
    }

    public async Task<string> ReadAllTextAsync(string assetFilename)
    {
        var fullPath = ResolveAssetFilePath(assetFilename);
        return await File.ReadAllTextAsync(fullPath);
    }
}