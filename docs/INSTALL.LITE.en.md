[简体中文](INSTALL.LITE.md) | **English**

# Install BetterLyrics Lite

Download the unsigned Windows x64 portable package, `BetterLyrics-Lite-<version>-x64-portable.zip` (and optional `SHA256SUMS.txt`), from the [latest release](https://github.com/DrivingGodJ/BetterLyrics-HDR/releases/latest). The archive includes the .NET and Windows App SDK runtimes. **No certificate import is required.**

1. Extract the archive to a permanent folder (for example `D:\Apps\BetterLyrics-Lite`).
2. Run `BetterLyrics-Lite\BetterLyrics.WinUI3.exe`.
3. Because the build is unsigned, if Windows SmartScreen appears on first launch, choose **More info → Run anyway**.

## Data directory and legacy MSIX migration

The portable edition stores data in `%LocalAppData%\BetterLyricsLite` (`LocalState` and `LocalCache`). On first launch, if an existing legacy MSIX Lite installation is found under `%LocalAppData%\Packages\DrivingGodJ.BetterLyricsLite_*`, settings, listening history, and lyrics/cover caches are automatically **copied** to the new directory without deleting the legacy data.

To update, exit the app and extract the newer release over your existing folder. The previous BetterLyrics HDR edition uses its own app identity and data directory and can coexist with Lite.

## Build from source

Install the .NET 10 SDK on Windows x64. Clone into a short path and run these commands from the repository root.

```powershell
$project = 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/BetterLyrics.WinUI3.csproj'
dotnet restore $project -p:Platform=x64 -r win-x64 -p:SelfContained=true --source https://api.nuget.org/v3/index.json --source https://pkgs.dev.azure.com/dotnet/CommunityToolkit/_packaging/CommunityToolkit-Labs/nuget/v3/index.json
dotnet build $project --no-restore -c Release -p:Platform=x64 -r win-x64 --self-contained -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:GenerateAppxPackageOnBuild=false -p:AppxPackageSigningEnabled=false
```

Use [New-ReleasePackage.ps1](../scripts/New-ReleasePackage.ps1) to package the resulting `bin/x64/Release/net10.0-windows10.0.26100.0/win-x64` directory as an unsigned portable ZIP (along with `SHA256SUMS.txt`).

```powershell
.\scripts\New-ReleasePackage.ps1 `
  -BuildOutput 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/bin/x64/Release/net10.0-windows10.0.26100.0/win-x64' `
  -StagingDirectory 'release-staging' `
  -OutputDirectory 'release-out' `
  -Architecture x64
```
