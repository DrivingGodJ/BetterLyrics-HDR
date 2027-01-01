using BetterLyrics.Core.Helpers;
using BetterLyrics.Core.Implementations.Services;
using BetterLyrics.Core.Interfaces.Providers;
using BetterLyrics.Core.Interfaces.Services;
using BetterLyrics.Core.Models.Domain;
using BetterLyrics.Core.Models.Settings;
using BetterLyrics.Core.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace BetterLyrics.Core.Tests.Implementations;

[TestClass]
public sealed class MonitorBindingAndMigrationTests
{
    private static readonly MonitorInfo PrimaryMonitor = new(
        "\\\\.\\DISPLAY2",
        @"\\?\DISPLAY#AOCB201#primary#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}",
        "U28G2G4R4",
        "E305:B201:PDRMAJA000375",
        true);

    private static readonly MonitorInfo SecondaryMonitor = new(
        "\\\\.\\DISPLAY1",
        @"\\?\DISPLAY#BNQ8073#secondary#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}",
        "BenQ PD3206U",
        "D109:8073:X1R00019019",
        true);

    private static readonly AppRect PrimaryBounds = new(0, 0, 2560, 1440);
    private static readonly AppRect SecondaryBounds = new(0, -1440, 2560, 1440);

    private static (MonitorBindingService Service, FakeMonitorProvider Provider, FakeSettingsService Settings) CreateFixture()
    {
        var provider = new FakeMonitorProvider(
            [SecondaryMonitor, PrimaryMonitor],
            new Dictionary<string, AppRect>(StringComparer.OrdinalIgnoreCase)
            {
                [PrimaryMonitor.GdiDeviceName] = PrimaryBounds,
                [SecondaryMonitor.GdiDeviceName] = SecondaryBounds
            },
            PrimaryMonitor.GdiDeviceName);

        var settings = new FakeSettingsService();
        var uiThread = new ImmediateUiThreadProvider();
        var service = new MonitorBindingService(
            settings,
            provider,
            uiThread,
            NullLogger<MonitorBindingService>.Instance);

        return (service, provider, settings);
    }

    [TestMethod]
    public void Normalize_TrimsEdidNewlineAndSanitizesNullDeviceName()
    {
        var (service, _, _) = CreateFixture();
        var status = new LyricsWindowStatus
        {
            MonitorDeviceName = null!,
            MonitorDevicePath = SecondaryMonitor.DevicePath,
            MonitorEdid = $"{SecondaryMonitor.EdidId}\n"
        };

        var resolved = service.Normalize(status);

        Assert.IsTrue(resolved);
        Assert.AreEqual(SecondaryMonitor.GdiDeviceName, status.MonitorDeviceName);
        Assert.AreEqual(SecondaryMonitor.EdidId, status.MonitorEdid);
        Assert.AreEqual(SecondaryBounds, status.MonitorBounds);
    }

    [TestMethod]
    public void NormalizeAll_PreservesDisconnectedBinding()
    {
        var (service, _, settings) = CreateFixture();
        var disconnected = new LyricsWindowStatus
        {
            Name = "标准模式",
            MonitorDeviceName = "\\\\.\\DISPLAY9",
            MonitorDevicePath = @"\\?\DISPLAY#SMKD1CE#virtual",
            MonitorEdid = "AB4D:D1CE:2896458C-13E6",
            MonitorBounds = new AppRect(0, 0, 3840, 2160),
            WindowBounds = new AppRect(468, 385, 2847, 1280)
        };
        settings.AppSettings.WindowBoundsRecords.Add(disconnected);

        service.NormalizeAll();

        Assert.AreEqual("\\\\.\\DISPLAY9", disconnected.MonitorDeviceName);
        Assert.AreEqual(@"\\?\DISPLAY#SMKD1CE#virtual", disconnected.MonitorDevicePath);
        Assert.AreEqual("AB4D:D1CE:2896458C-13E6", disconnected.MonitorEdid);
    }

    [TestMethod]
    public void NormalizeAll_OnStartupRebindsDisconnectedNonWallpaperWindowsOnly()
    {
        var (service, _, settings) = CreateFixture();
        var standard = new LyricsWindowStatus
        {
            Name = "标准模式",
            MonitorDeviceName = null!,
            MonitorDevicePath = @"\\?\DISPLAY#SMKD1CE#virtual",
            MonitorEdid = "AB4D:D1CE:2896458C-13E6",
            MonitorBounds = new AppRect(0, 0, 3840, 2160),
            WindowBounds = new AppRect(3000, 1600, 2847, 1280)
        };
        var wallpaper = new LyricsWindowStatus
        {
            Name = "壁纸模式",
            WallpaperEngineBindingPath = @"C:\wallpapers\scene\project.json",
            MonitorDeviceName = "\\\\.\\DISPLAY9",
            MonitorDevicePath = @"\\?\DISPLAY#SMKD1CE#virtual",
            MonitorEdid = "AB4D:D1CE:2896458C-13E6",
            MonitorBounds = new AppRect(0, 0, 3840, 2160),
            WindowBounds = new AppRect(468, 385, 1600, 900)
        };
        settings.AppSettings.WindowBoundsRecords.Add(standard);
        settings.AppSettings.WindowBoundsRecords.Add(wallpaper);

        service.NormalizeAll(fallbackDisconnectedToPrimary: true);

        Assert.AreEqual(PrimaryMonitor.GdiDeviceName, standard.MonitorDeviceName);
        Assert.AreEqual(PrimaryMonitor.DevicePath, standard.MonitorDevicePath);
        Assert.AreEqual(PrimaryMonitor.EdidId, standard.MonitorEdid);
        Assert.AreEqual(PrimaryBounds, standard.MonitorBounds);
        Assert.IsTrue(standard.WindowBounds.IntersectsWith(PrimaryBounds));
        Assert.IsTrue(standard.WindowBounds.Width <= PrimaryBounds.Width);

        Assert.AreEqual("\\\\.\\DISPLAY9", wallpaper.MonitorDeviceName);
        Assert.AreEqual(@"\\?\DISPLAY#SMKD1CE#virtual", wallpaper.MonitorDevicePath);
        Assert.AreEqual("AB4D:D1CE:2896458C-13E6", wallpaper.MonitorEdid);
    }

    [TestMethod]
    public void BindToMonitor_UpdatesIdentityAndClampsBoundsForStandardAndTaskbarModes()
    {
        var (service, _, _) = CreateFixture();

        var standard = new LyricsWindowStatus
        {
            IsPinToTaskbar = false,
            MonitorBounds = new AppRect(0, 0, 3840, 2160),
            WindowBounds = new AppRect(468, 385, 2847, 1280)
        };

        service.BindToMonitor(standard, SecondaryMonitor);

        Assert.AreEqual(SecondaryMonitor.DevicePath, standard.MonitorDevicePath);
        Assert.AreEqual(SecondaryMonitor.EdidId, standard.MonitorEdid);
        Assert.AreEqual(SecondaryMonitor.GdiDeviceName, standard.MonitorDeviceName);
        Assert.AreEqual(SecondaryBounds, standard.MonitorBounds);
        Assert.IsTrue(standard.WindowBounds.IntersectsWith(SecondaryBounds));
        Assert.IsTrue(standard.WindowBounds.Width <= SecondaryBounds.Width);
        Assert.IsTrue(standard.WindowBounds.Height <= SecondaryBounds.Height);

        var taskbar = new LyricsWindowStatus
        {
            IsPinToTaskbar = true,
            MonitorBounds = PrimaryBounds,
            WindowBounds = new AppRect(0, 1376, 800, 64)
        };

        service.BindToMonitor(taskbar, SecondaryMonitor);

        Assert.AreEqual(SecondaryMonitor.GdiDeviceName, taskbar.MonitorDeviceName);
        Assert.AreEqual(SecondaryBounds, taskbar.MonitorBounds);
        Assert.AreEqual(SecondaryBounds.Bottom - 64, taskbar.WindowBounds.Y);
        Assert.AreEqual(64, taskbar.WindowBounds.Height);
    }

    [TestMethod]
    public void EnsureConnectedForUserOpen_RebindsDisconnectedVirtualMonitorToPrimary()
    {
        var (service, _, _) = CreateFixture();
        var status = new LyricsWindowStatus
        {
            Name = "标准模式",
            MonitorDeviceName = null!,
            MonitorDevicePath = @"\\?\DISPLAY#SMKD1CE#1&15ecd195&1&UID257#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}",
            MonitorEdid = "AB4D:D1CE:2896458C-13E6",
            MonitorBounds = new AppRect(0, 0, 3840, 2160),
            WindowBounds = new AppRect(3000, 1600, 2847, 1280)
        };

        var result = service.EnsureConnectedForUserOpen(status);

        Assert.IsTrue(result);
        Assert.AreEqual(PrimaryMonitor.GdiDeviceName, status.MonitorDeviceName);
        Assert.AreEqual(PrimaryMonitor.DevicePath, status.MonitorDevicePath);
        Assert.AreEqual(PrimaryMonitor.EdidId, status.MonitorEdid);
        Assert.AreEqual(PrimaryBounds, status.MonitorBounds);
        Assert.IsTrue(status.WindowBounds.IntersectsWith(PrimaryBounds));
        Assert.IsTrue(status.WindowBounds.Width <= PrimaryBounds.Width);
    }

    [TestMethod]
    public void WindowSettingsControlViewModel_DoesNotWipeDisconnectedMonitorAndRebindsOnSelection()
    {
        var (service, provider, settings) = CreateFixture();
        var status = new LyricsWindowStatus
        {
            Name = "标准模式",
            MonitorDeviceName = "\\\\.\\DISPLAY9",
            MonitorDevicePath = @"\\?\DISPLAY#SMKD1CE#virtual",
            MonitorEdid = "AB4D:D1CE:2896458C-13E6",
            MonitorBounds = new AppRect(0, 0, 3840, 2160),
            WindowBounds = new AppRect(468, 385, 1600, 900)
        };
        settings.AppSettings.WindowBoundsRecords.Add(status);

        var vm = new WindowSettingsControlViewModel(settings, provider, service, new ImmediateUiThreadProvider());
        vm.SetLyricsWindowStatus(status);

        Assert.IsNull(vm.SelectedMonitor);
        Assert.AreEqual("\\\\.\\DISPLAY9", status.MonitorDeviceName);
        Assert.AreEqual(@"\\?\DISPLAY#SMKD1CE#virtual", status.MonitorDevicePath);
        Assert.IsTrue(vm.IsManaged);

        vm.SelectedMonitor = SecondaryMonitor;

        Assert.AreEqual(SecondaryMonitor.GdiDeviceName, status.MonitorDeviceName);
        Assert.AreEqual(SecondaryMonitor.DevicePath, status.MonitorDevicePath);
        Assert.AreEqual(SecondaryMonitor.EdidId, status.MonitorEdid);
        Assert.AreEqual(SecondaryBounds, status.MonitorBounds);
    }

    [TestMethod]
    public void MigrateLegacyMsixDataIfNeeded_CopiesStateAndCachesWithoutLogsAndPreservesSource()
    {
        var root = Path.Combine(Path.GetTempPath(), "BetterLyrics.MigrationTests", Guid.NewGuid().ToString("N"));
        try
        {
            var packagesRoot = Path.Combine(root, "Packages");
            var legacyPkg = Path.Combine(packagesRoot, "DrivingGodJ.BetterLyricsLite_d53kky4kpw8j0");
            var legacySettingsDir = Path.Combine(legacyPkg, "LocalState", "settings");
            var legacyLyricsDir = Path.Combine(legacyPkg, "LocalCache", "lyrics");
            var legacyArtDir = Path.Combine(legacyPkg, "LocalCache", "album-art", "netease");
            var legacyLogsDir = Path.Combine(legacyPkg, "LocalCache", "logs");

            Directory.CreateDirectory(legacySettingsDir);
            Directory.CreateDirectory(legacyLyricsDir);
            Directory.CreateDirectory(legacyArtDir);
            Directory.CreateDirectory(legacyLogsDir);

            File.WriteAllText(Path.Combine(legacySettingsDir, "settings.json"), "{\"Version\":\"1.0.13.0\"}");
            File.WriteAllText(Path.Combine(legacyPkg, "LocalState", "play-history.litedb"), "history");
            File.WriteAllText(Path.Combine(legacyLyricsDir, "lyrics-cache.litedb"), "lyrics");
            File.WriteAllText(Path.Combine(legacyArtDir, "cover.jpg"), "cover");
            File.WriteAllText(Path.Combine(legacyLogsDir, "log-20270101.txt"), "old-log");

            var targetLocal = Path.Combine(root, "Unpackaged", "LocalState");
            var targetCache = Path.Combine(root, "Unpackaged", "LocalCache");

            Assert.IsTrue(PathHelper.MigrateLegacyMsixDataIfNeeded(targetLocal, targetCache, packagesRoot));
            Assert.IsTrue(File.Exists(Path.Combine(targetLocal, "settings", "settings.json")));
            Assert.IsTrue(File.Exists(Path.Combine(targetLocal, "play-history.litedb")));
            Assert.IsTrue(File.Exists(Path.Combine(targetCache, "lyrics", "lyrics-cache.litedb")));
            Assert.IsTrue(File.Exists(Path.Combine(targetCache, "album-art", "netease", "cover.jpg")));
            Assert.IsFalse(File.Exists(Path.Combine(targetCache, "logs", "log-20270101.txt")));
            Assert.IsTrue(File.Exists(Path.Combine(legacySettingsDir, "settings.json")));

            // Running again when target settings.json already exists is a no-op.
            File.WriteAllText(Path.Combine(targetLocal, "settings", "settings.json"), "{\"Version\":\"1.0.14.0\"}");
            Assert.IsFalse(PathHelper.MigrateLegacyMsixDataIfNeeded(targetLocal, targetCache, packagesRoot));
            StringAssert.Contains(File.ReadAllText(Path.Combine(targetLocal, "settings", "settings.json")), "1.0.14.0");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    private sealed class ImmediateUiThreadProvider : IAppUIThreadProvider
    {
        public void Initialize(object? obj) { }
        public void Execute(Action action) => action();
        public Task RunAsync(Action action)
        {
            action();
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public AppSettings AppSettings { get; set; } = new();
        public bool ImportSettings(string importPath) => false;
        public void ExportSettings(string exportPath) { }
        public void TryWriteImmediately() { }
    }

    private sealed class FakeMonitorProvider(
        IReadOnlyList<MonitorInfo> monitors,
        IReadOnlyDictionary<string, AppRect> rects,
        string primaryGdi) : IMonitorProvider
    {
        public bool IsDisplayOn => true;
        public event EventHandler<bool>? DisplayStatusChanged;
        public event EventHandler? MonitorsChanged;
        public IEnumerable<string> GetAllMonitorDeviceNames() => monitors.Select(m => m.GdiDeviceName);
        public IReadOnlyList<MonitorInfo> GetMonitors() => monitors;
        public IReadOnlyList<MonitorInfo> RefreshMonitors() => monitors;

        public MonitorInfo? ResolveMonitor(string? devicePath, string? edidId, string? legacyDeviceName,
            AppRect? savedBounds = null)
        {
            if (!string.IsNullOrWhiteSpace(devicePath))
            {
                var p = devicePath.Trim();
                var byPath = monitors.FirstOrDefault(m => string.Equals(m.DevicePath?.Trim(), p, StringComparison.OrdinalIgnoreCase));
                if (byPath is not null) return byPath;
            }

            if (!string.IsNullOrWhiteSpace(edidId))
            {
                var e = edidId.Trim();
                var byEdid = monitors.FirstOrDefault(m => string.Equals(m.EdidId?.Trim(), e, StringComparison.OrdinalIgnoreCase));
                if (byEdid is not null) return byEdid;
            }

            if (!string.IsNullOrWhiteSpace(legacyDeviceName))
            {
                var n = legacyDeviceName.Trim();
                var byName = monitors.FirstOrDefault(m => string.Equals(m.GdiDeviceName?.Trim(), n, StringComparison.OrdinalIgnoreCase));
                if (byName is not null) return byName;
            }

            return null;
        }

        public bool IsMonitorConnected(string? devicePath, string? edidId, string? legacyDeviceName,
            AppRect? savedBounds = null)
        {
            if (!string.IsNullOrWhiteSpace(legacyDeviceName) &&
                string.Equals(legacyDeviceName, primaryGdi, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return ResolveMonitor(devicePath, edidId, legacyDeviceName, savedBounds) is not null;
        }

        public AppRect GetMonitorRectFromDeviceName(string deviceName) =>
            rects.TryGetValue(deviceName, out var rect) ? rect : PrimaryBounds;

        public (string, AppRect) GetPrimaryMonitorInfo() => (primaryGdi, GetMonitorRectFromDeviceName(primaryGdi));
        public string GetPrimaryMonitorDeviceName() => primaryGdi;
        public (string, AppRect) GetMonitorInfoFromWindow(object? window) => GetPrimaryMonitorInfo();
        public void SetKeepScreenOn(bool keepOn) { }
    }
}
