using BetterLyrics.Core.Interfaces.Providers;
using BetterLyrics.Core.Interfaces.Services;
using BetterLyrics.Core.Models.Domain;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace BetterLyrics.Core.Tests;

[TestClass]
public sealed class TestBootstrap
{
    [AssemblyInitialize]
    public static void Initialize(TestContext _)
    {
        Ioc.Default.ConfigureServices(new ServiceCollection()
            .AddSingleton<ILocalizationService>(new Localization())
            .AddSingleton<IStringConverterProvider>(new Converter())
            .AddSingleton<IMonitorProvider>(new DefaultMonitorProvider())
            .BuildServiceProvider());
    }

    private sealed class Localization : ILocalizationService
    {
        public string GetLocalizedString(string id) => id;
    }

    private sealed class Converter : IStringConverterProvider
    {
        public string RomajiToKanji(string romaji) => romaji;
    }

    private sealed class DefaultMonitorProvider : IMonitorProvider
    {
        private static readonly AppRect PrimaryBounds = new(0, 0, 1920, 1080);
        public bool IsDisplayOn => true;
        public event EventHandler<bool>? DisplayStatusChanged;
        public event EventHandler? MonitorsChanged;
        public IEnumerable<string> GetAllMonitorDeviceNames() => ["\\\\.\\DISPLAY1"];
        public IReadOnlyList<MonitorInfo> GetMonitors() => [new("\\\\.\\DISPLAY1", "PATH1", "Primary", "EDID1", true)];
        public IReadOnlyList<MonitorInfo> RefreshMonitors() => GetMonitors();
        public MonitorInfo? ResolveMonitor(string? devicePath, string? edidId, string? legacyDeviceName, AppRect? savedBounds = null) => GetMonitors()[0];
        public bool IsMonitorConnected(string? devicePath, string? edidId, string? legacyDeviceName, AppRect? savedBounds = null) => true;
        public AppRect GetMonitorRectFromDeviceName(string deviceName) => PrimaryBounds;
        public (string, AppRect) GetPrimaryMonitorInfo() => ("\\\\.\\DISPLAY1", PrimaryBounds);
        public string GetPrimaryMonitorDeviceName() => "\\\\.\\DISPLAY1";
        public (string, AppRect) GetMonitorInfoFromWindow(object? window) => ("\\\\.\\DISPLAY1", PrimaryBounds);
        public void SetKeepScreenOn(bool keepOn) { }
    }
}
