**简体中文** | [English](INSTALL.LITE.en.md)

# 安装 BetterLyrics Lite

从 [最新 Release](https://github.com/DrivingGodJ/BetterLyrics-HDR/releases/latest) 下载 Windows x64 免签名便携包 `BetterLyrics-Lite-<版本>-x64-portable.zip`（以及可选的 `SHA256SUMS.txt` 用于校验文件）。压缩包已包含 .NET 和 Windows App SDK 运行时，**无需导入任何证书**。

1. 将压缩包解压到固定目录（例如 `D:\Apps\BetterLyrics-Lite`）。
2. 双击运行 `BetterLyrics-Lite\BetterLyrics.WinUI3.exe`。
3. 由于软件未进行商业代码签名，首次运行时若出现 Windows SmartScreen 提示，点击**更多信息 → 仍要运行**即可。

## 数据目录与旧版 MSIX 迁移

便携版将数据保存在 `%LocalAppData%\BetterLyricsLite`（`LocalState` 与 `LocalCache`）。首次启动时，若检测到旧版 MSIX Lite 的配置（`%LocalAppData%\Packages\DrivingGodJ.BetterLyricsLite_*`），程序会自动**复制**原有设置、听歌记录和歌词/封面缓存到新目录，不会删除旧版数据。

升级便携版时，退出程序后用新版文件覆盖原解压目录即可。旧版 BetterLyrics HDR 使用独立的应用标识和数据目录，可与 Lite 并存。

## 从源码构建

在 Windows x64 上安装 .NET 10 SDK。将仓库放在较短的路径下，从仓库根目录运行。

```powershell
$project = 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/BetterLyrics.WinUI3.csproj'
dotnet restore $project -p:Platform=x64 -r win-x64 -p:SelfContained=true --source https://api.nuget.org/v3/index.json --source https://pkgs.dev.azure.com/dotnet/CommunityToolkit/_packaging/CommunityToolkit-Labs/nuget/v3/index.json
dotnet build $project --no-restore -c Release -p:Platform=x64 -r win-x64 --self-contained -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:GenerateAppxPackageOnBuild=false -p:AppxPackageSigningEnabled=false
```

使用 [New-ReleasePackage.ps1](../scripts/New-ReleasePackage.ps1) 将上一步生成的 `bin/x64/Release/net10.0-windows10.0.26100.0/win-x64` 打包为免签名便携 ZIP（同时生成 `SHA256SUMS.txt`）。

```powershell
.\scripts\New-ReleasePackage.ps1 `
  -BuildOutput 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/bin/x64/Release/net10.0-windows10.0.26100.0/win-x64' `
  -StagingDirectory 'release-staging' `
  -OutputDirectory 'release-out' `
  -Architecture x64
```
