# Build the merged QoL plugin and assemble a modular release folder/zip.
# Submodule DLLs are taken from BepInEx\plugins (or built beforehand with their build.ps1).
param(
    [string]$GamePath = $(if ($env:ATOM_GAME_PATH) { $env:ATOM_GAME_PATH } else { "D:\Game\ATOM RPG Trudograd" }),
    [string]$Version = (Get-Content (Join-Path (Split-Path -Parent $PSScriptRoot) "VERSION") -Raw).Trim(),
    [switch]$Zip
)
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $repo "dist"
& pwsh -NoProfile -File (Join-Path $PSScriptRoot "build-qol.ps1") -GamePath $GamePath
if ($LASTEXITCODE -ne 0) { throw "QoL 构建失败" }

$stage = Join-Path $dist ("Trudograd.QoL-" + $Version)
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$plugStage = Join-Path $stage "BepInEx\plugins"
New-Item -ItemType Directory -Force -Path $plugStage | Out-Null
Copy-Item (Join-Path $dist "Trudograd.QoL.dll") $plugStage

$submodules = @("AttachmentFit.dll","AttachmentPlus.dll","CraftingPerks.dll","ItemDuplicator.dll","StatusTimer.dll","HighStakesBet.dll","BlackjackTweaks.dll","ABSGCheats.dll")
$livePlugins = Join-Path $GamePath "BepInEx\plugins"
foreach ($dll in $submodules) {
    $src = Join-Path $livePlugins $dll
    if (-not (Test-Path $src)) {
        $off = "$src.off"
        if (Test-Path $off) { $src = $off }
    }
    if (Test-Path $src) {
        Copy-Item $src (Join-Path $plugStage $dll)
    } else {
        Write-Warning "缺少子模块 DLL，跳过: $dll（请先用该模块的 build.ps1 构建）"
    }
}
Copy-Item (Join-Path $repo "README.md") $stage
Copy-Item (Join-Path $repo "README.zh-CN.md") $stage
Copy-Item (Join-Path $repo "VERSION") $stage
$cfgDir = Join-Path $stage "BepInEx\config"
New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null
$attIni = Join-Path $repo "modules\Attachments\AttachmentPlus\examples\attachments.ini"
if (Test-Path $attIni) {
    $attDst = Join-Path $cfgDir "AttachmentPlus"
    New-Item -ItemType Directory -Force -Path $attDst | Out-Null
    Copy-Item $attIni $attDst
}
if ($Zip) {
    $zipPath = Join-Path $dist ("Trudograd.QoL." + $Version + ".zip")
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zipPath
    Write-Host ("Packaged: " + $zipPath) -ForegroundColor Green
} else {
    Write-Host ("Staged: " + $stage) -ForegroundColor Green
}
