**简体中文** | [English](INSTALL.LITE.en.md)

# 安装 BetterLyrics Lite

从 [最新 Release](https://github.com/DrivingGodJ/BetterLyrics-HDR/releases/latest) 下载 Windows x64 免签名安装包 `BetterLyrics-Lite-<版本>-x64-Setup.exe`（以及可选的 `SHA256SUMS.txt` 用于校验文件）。安装包已包含 .NET 和 Windows App SDK 运行时，**无需导入任何证书**。

1. 双击运行 `BetterLyrics-Lite-<版本>-x64-Setup.exe`。
2. 由于安装包未进行商业代码签名，首次运行时若出现 Windows SmartScreen 提示，点击**更多信息 → 仍要运行**即可。
3. 默认按当前用户安装到 `%LocalAppData%\Programs\BetterLyrics Lite`（无需管理员权限），并自动创建开始菜单快捷方式及 `betterlyricslite://` 协议。
4. 安装完成后从开始菜单打开 **BetterLyrics Lite**；升级时直接运行新版安装包覆盖即可；如需卸载，在 **Windows 设置 → 应用** 中卸载（会保留个人配置与听歌记录）。

## 数据目录与旧版 MSIX 迁移

BetterLyrics Lite 将数据保存在 `%LocalAppData%\BetterLyricsLite`（`LocalState` 与 `LocalCache`）。安装器默认会安全地将旧版 MSIX Lite（`DrivingGodJ.BetterLyricsLite_*`）的设置、听歌记录和歌词/封面缓存**复制**到新目录，并在确认数据就绪后自动卸载旧版 MSIX，避免新旧版本同时运行或托盘重复（安装向导中可取消勾选此选项）。

旧版 BetterLyrics HDR 使用独立的应用标识和数据目录，可与 Lite 并存。

## 从源码构建

在 Windows x64 上安装 **.NET 10 SDK** 和 **Inno Setup 6**。将仓库放在较短的路径下，从仓库根目录运行。

```powershell
$project = 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/BetterLyrics.WinUI3.csproj'
dotnet restore $project -p:Platform=x64 -r win-x64 -p:SelfContained=true --source https://api.nuget.org/v3/index.json --source https://pkgs.dev.azure.com/dotnet/CommunityToolkit/_packaging/CommunityToolkit-Labs/nuget/v3/index.json
dotnet build $project --no-restore -c Release -p:Platform=x64 -r win-x64 --self-contained -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:GenerateAppxPackageOnBuild=false -p:AppxPackageSigningEnabled=false
```

使用 [New-ReleasePackage.ps1](../scripts/New-ReleasePackage.ps1)（调用 [BetterLyricsLite.iss](../scripts/BetterLyricsLite.iss)）将上一步生成的 `bin/x64/Release/net10.0-windows10.0.26100.0/win-x64` 打包为免签名安装器 `.exe`（同时生成 `SHA256SUMS.txt`）。

```powershell
.\scripts\New-ReleasePackage.ps1 `
  -BuildOutput 'src/BetterLyrics.DotNet/BetterLyrics.WinUI3/BetterLyrics.WinUI3/bin/x64/Release/net10.0-windows10.0.26100.0/win-x64' `
  -StagingDirectory 'release-staging' `
  -OutputDirectory 'release-out' `
  -Architecture x64
```
