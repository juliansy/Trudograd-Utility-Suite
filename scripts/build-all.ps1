# Build every module in the repository by invoking each module's existing build.ps1.
# Current stage: module build scripts still use machine-specific game/SDK paths.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Write-Host "=== Building merged QoL ===" -ForegroundColor Cyan
& pwsh -NoProfile -File (Join-Path $PSScriptRoot "build-qol.ps1")
$modules = Get-ChildItem (Join-Path $root "modules") -Recurse -Filter "build.ps1" -File
foreach ($m in $modules) {
    if ($m.Directory.FullName -match "\\modules\\QoL\\") { continue }
    Write-Host "=== Building $($m.Directory.Name) ===" -ForegroundColor Cyan
    & pwsh -NoProfile -File $m.FullName
}
Write-Host "All module builds finished." -ForegroundColor Green
