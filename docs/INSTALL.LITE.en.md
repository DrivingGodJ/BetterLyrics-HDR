[简体中文](INSTALL.LITE.md) | **English**

# Install BetterLyrics Lite

Download the unsigned Windows x64 installer, `BetterLyrics-Lite-<version>-x64-Setup.exe` (and optional `SHA256SUMS.txt`), from the [latest release](https://github.com/DrivingGodJ/BetterLyrics-HDR/releases/latest). The installer includes the .NET and Windows App SDK runtimes. **No certificate import is required.**

1. Run `BetterLyrics-Lite-<version>-x64-Setup.exe`.
2. Because the installer is unsigned, if Windows SmartScreen appears on first launch, choose **More info → Run anyway**.
3. By default, it installs per-user into `%LocalAppData%\Programs\BetterLyrics Lite` without requiring administrator rights, creating a Start Menu shortcut and registering the `betterlyricslite://` protocol.
4. Launch **BetterLyrics Lite** from the Start menu. To update, run the newer installer directly over your existing installation. Uninstall anytime from **Windows Settings → Apps** (your settings and listening history are preserved).

## Data directory and legacy MSIX migration

BetterLyrics Lite stores data in `%LocalAppData%\BetterLyricsLite` (`LocalState` and `LocalCache`). By default, the installer safely **copies** settings, listening history, and lyrics/cover caches from any legacy MSIX Lite package (`DrivingGodJ.BetterLyricsLite_*`), verifies the settings file, and then removes the legacy MSIX package to prevent duplicate tray icons and startup entries (you can uncheck this task during setup).

The previous BetterLyrics HDR edition uses its own app identity and data directory and can coexist with Lite.

## Build from source

Install the **.NET 10 SDK** and **Inno Setup 6** on Windows x64. Clone into a short path and run these commands from the repository root.

```powershell
$project = 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/BetterLyrics.WinUI3.csproj'
dotnet restore $project -p:Platform=x64 -r win-x64 -p:SelfContained=true --source https://api.nuget.org/v3/index.json --source https://pkgs.dev.azure.com/dotnet/CommunityToolkit/_packaging/CommunityToolkit-Labs/nuget/v3/index.json
dotnet build $project --no-restore -c Release -p:Platform=x64 -r win-x64 --self-contained -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:GenerateAppxPackageOnBuild=false -p:AppxPackageSigningEnabled=false
```

Use [New-ReleasePackage.ps1](../scripts/New-ReleasePackage.ps1) (which compiles [BetterLyricsLite.iss](../scripts/BetterLyricsLite.iss)) to package the resulting `bin/x64/Release/net10.0-windows10.0.26100.0/win-x64` directory as an unsigned `.exe` installer (along with `SHA256SUMS.txt`).

```powershell
.\scripts\New-ReleasePackage.ps1 `
  -BuildOutput 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/bin/x64/Release/net10.0-windows10.0.26100.0/win-x64' `
  -StagingDirectory 'release-staging' `
  -OutputDirectory 'release-out' `
  -Architecture x64
```
