$ErrorActionPreference = 'SilentlyContinue'

function Copy-DirectoryRecursive {
    param(
        [Parameter(Mandatory)][string]$SourceDir,
        [Parameter(Mandatory)][string]$TargetDir
    )

    if (-not (Test-Path -LiteralPath $SourceDir)) { return }
    New-Item -ItemType Directory -Path $TargetDir -Force | Out-Null

    Get-ChildItem -LiteralPath $SourceDir -File -ErrorAction SilentlyContinue | ForEach-Object {
        $dest = Join-Path $TargetDir $_.Name
        if (-not (Test-Path -LiteralPath $dest)) {
            Copy-Item -LiteralPath $_.FullName -Destination $dest -ErrorAction SilentlyContinue
        }
    }

    Get-ChildItem -LiteralPath $SourceDir -Directory -ErrorAction SilentlyContinue | ForEach-Object {
        Copy-DirectoryRecursive -SourceDir $_.FullName -TargetDir (Join-Path $TargetDir $_.Name)
    }
}

$pkgs = @(Get-AppxPackage -Name 'DrivingGodJ.BetterLyricsLite' -ErrorAction SilentlyContinue)
if ($pkgs.Count -eq 0) { exit 0 }

$targetRoot = Join-Path $env:LOCALAPPDATA 'BetterLyricsLite'
$targetLocal = Join-Path $targetRoot 'LocalState'
$targetCache = Join-Path $targetRoot 'LocalCache'
$targetSettings = Join-Path $targetLocal 'settings\settings.json'

$packagesRoot = Join-Path $env:LOCALAPPDATA 'Packages'
$legacyCandidates = @()
if (Test-Path -LiteralPath $packagesRoot) {
    $legacyCandidates = @(
        Get-ChildItem -LiteralPath $packagesRoot -Directory -Filter 'DrivingGodJ.BetterLyricsLite_*' -ErrorAction SilentlyContinue |
            ForEach-Object {
                $settingsPath = Join-Path $_.FullName 'LocalState\settings\settings.json'
                if (Test-Path -LiteralPath $settingsPath) {
                    [PSCustomObject]@{
                        Directory    = $_.FullName
                        SettingsPath = $settingsPath
                        LastWrite    = (Get-Item -LiteralPath $settingsPath).LastWriteTimeUtc
                        IsDefault    = ($_.Name -ieq 'DrivingGodJ.BetterLyricsLite_d53kky4kpw8j0')
                    }
                }
            } |
            Sort-Object @{ Expression = { $_.LastWrite }; Descending = $true },
                        @{ Expression = { $_.IsDefault }; Descending = $true }
    )
}

if ($legacyCandidates.Count -gt 0 -and -not (Test-Path -LiteralPath $targetSettings)) {
    $sourceDir = $legacyCandidates[0].Directory
    Copy-DirectoryRecursive -SourceDir (Join-Path $sourceDir 'LocalState') -TargetDir $targetLocal
    Copy-DirectoryRecursive -SourceDir (Join-Path $sourceDir 'LocalCache\lyrics') -TargetDir (Join-Path $targetCache 'lyrics')
    Copy-DirectoryRecursive -SourceDir (Join-Path $sourceDir 'LocalCache\album-art') -TargetDir (Join-Path $targetCache 'album-art')

    # Never remove the legacy MSIX package if user settings failed to copy.
    if (-not (Test-Path -LiteralPath $targetSettings)) {
        exit 0
    }
}

foreach ($pkg in $pkgs) {
    Remove-AppxPackage -Package $pkg.PackageFullName -ErrorAction SilentlyContinue
}

exit 0
