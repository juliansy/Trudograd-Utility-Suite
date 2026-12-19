# Build every module in the repository by invoking each module's existing build.ps1.
# Current stage: module build scripts still use machine-specific game/SDK paths.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$modules = Get-ChildItem (Join-Path $root "modules") -Recurse -Filter "build.ps1" -File
foreach ($m in $modules) {
    Write-Host "=== Building $($m.Directory.Name) ===" -ForegroundColor Cyan
    & pwsh -NoProfile -File $m.FullName
}
Write-Host "All module builds finished." -ForegroundColor Green
