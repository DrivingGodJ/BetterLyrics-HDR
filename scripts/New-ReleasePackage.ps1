param(
    [Parameter(Mandatory)][string]$BuildOutput,
    [Parameter(Mandatory)][string]$StagingDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$Version = '',
    [ValidateSet('x64', 'x86', 'arm64')][string]$Architecture = 'x64',
    [string]$InnoSetupCompiler = ''
)

$ErrorActionPreference = 'Stop'

$build = (Resolve-Path -LiteralPath $BuildOutput).Path

if ([string]::IsNullOrWhiteSpace($Version)) {
    $csprojPath = Join-Path $PSScriptRoot '..\src\BetterLyrics.DotNet\BetterLyrics.WinUI3\BetterLyrics.WinUI3\BetterLyrics.WinUI3.csproj'
    [xml]$csproj = Get-Content -Raw -LiteralPath $csprojPath
    $Version = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
    if ([string]::IsNullOrWhiteSpace($Version)) {
        throw 'Could not determine version from BetterLyrics.WinUI3.csproj. Pass -Version explicitly.'
    }
}

$iscc = $InnoSetupCompiler
if ([string]::IsNullOrWhiteSpace($iscc)) {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) {
        $iscc = $cmd.Source
    } else {
        $candidates = @(
            'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
            'C:\Program Files\Inno Setup 6\ISCC.exe'
        )
        $iscc = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }
}
if ([string]::IsNullOrWhiteSpace($iscc) -or -not (Test-Path -LiteralPath $iscc)) {
    throw 'Inno Setup 6 compiler (ISCC.exe) was not found. Install Inno Setup 6 or pass -InnoSetupCompiler.'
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

$licensePath = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\LICENSE')).Path
Copy-Item -LiteralPath $licensePath -Destination $appStaging -Force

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

$issPath = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'BetterLyricsLite.iss')).Path
$migrateScriptPath = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'Migrate-LegacyMsix.ps1')).Path
$iconPath = (Resolve-Path -LiteralPath (Join-Path $appStaging 'Logo.ico')).Path
$outputBase = 'BetterLyrics-Lite-{0}-{1}-Setup' -f $Version, $Architecture

Write-Host "Using ISCC: $iscc"
& $iscc `
    "/DAppVersion=$Version" `
    "/DSourceDir=$appStaging" `
    "/DOutputDir=$output" `
    "/DOutputBaseFilename=$outputBase" `
    "/DLicenseFile=$licensePath" `
    "/DIconFile=$iconPath" `
    "/DMigrateScript=$migrateScriptPath" `
    $issPath
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed with exit code $LASTEXITCODE." }

$setupName = "$outputBase.exe"
$setupPath = Join-Path $output $setupName
if (-not (Test-Path -LiteralPath $setupPath)) {
    throw "Expected installer was not created: $setupPath"
}

$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $setupPath).Hash.ToLowerInvariant()
$sumsPath = Join-Path $output 'SHA256SUMS.txt'
[System.IO.File]::WriteAllText($sumsPath, "$hash  $setupName`n", [System.Text.UTF8Encoding]::new($false))

Write-Host "Packaged: $setupPath"
Write-Host "SHA256:   $hash"
