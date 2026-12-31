param(
    [Parameter(Mandatory)][string]$BuildOutput,
    [Parameter(Mandatory)][string]$StagingDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$Version = '',
    [ValidateSet('x64', 'x86', 'arm64')][string]$Architecture = 'x64'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$build = (Resolve-Path -LiteralPath $BuildOutput).Path

if ([string]::IsNullOrWhiteSpace($Version)) {
    $csprojPath = Join-Path $PSScriptRoot '..\src\BetterLyrics.DotNet\BetterLyrics.WinUI3\BetterLyrics.WinUI3\BetterLyrics.WinUI3.csproj'
    [xml]$csproj = Get-Content -Raw -LiteralPath $csprojPath
    $Version = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
    if ([string]::IsNullOrWhiteSpace($Version)) {
        throw 'Could not determine version from BetterLyrics.WinUI3.csproj. Pass -Version explicitly.'
    }
}

if (Test-Path -LiteralPath $StagingDirectory) { throw 'Choose a new staging directory.' }
New-Item -ItemType Directory -Path $StagingDirectory, $OutputDirectory -Force | Out-Null
$stagingRoot = (Resolve-Path -LiteralPath $StagingDirectory).Path
$output = (Resolve-Path -LiteralPath $OutputDirectory).Path
$appStaging = Join-Path $stagingRoot 'BetterLyrics-Lite'
New-Item -ItemType Directory -Path $appStaging -Force | Out-Null

& robocopy.exe $build $appStaging /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP /XF '*.pdb' '*.lib' '*.exp' 'AppxManifest.xml'
if ($LASTEXITCODE -ge 8) { throw "Could not stage the build. Robocopy exit code $LASTEXITCODE." }
$global:LASTEXITCODE = 0

$appPri = Join-Path $appStaging 'BetterLyrics.WinUI3.pri'
if (Test-Path -LiteralPath $appPri) {
    Copy-Item -LiteralPath $appPri -Destination (Join-Path $appStaging 'resources.pri') -Force
}

Copy-Item -LiteralPath (Join-Path $PSScriptRoot '..\LICENSE') -Destination $appStaging -Force

$requiredFiles = @(
    'BetterLyrics.WinUI3.exe',
    'resources.pri',
    'Logo.ico',
    'Assets\Logo.ico',
    'Assets\LogoWhite.ico',
    'Assets\LogoBlack.ico',
    'Assets\Fonts\SegoeFluentIcons.ttf',
    'Microsoft.WinUI.dll'
)
foreach ($relativePath in $requiredFiles) {
    $fullPath = Join-Path $appStaging $relativePath
    if (-not (Test-Path -LiteralPath $fullPath)) {
        throw "Required runtime file is missing from the staged package: $relativePath"
    }
}

$zipName = 'BetterLyrics-Lite-{0}-{1}-portable.zip' -f $Version, $Architecture
$zipPath = Join-Path $output $zipName
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }

[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $appStaging,
    $zipPath,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $true)

$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
$sumsPath = Join-Path $output 'SHA256SUMS.txt'
[System.IO.File]::WriteAllText($sumsPath, "$hash  $zipName`n", [System.Text.UTF8Encoding]::new($false))

Write-Host "Packaged: $zipPath"
Write-Host "SHA256:   $hash"
