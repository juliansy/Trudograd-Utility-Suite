# Build the merged QoL plugin (Trudograd.QoL.dll) from modules/QoL/*/*.cs.
# Each module keeps its own BepInPlugin GUID and config file for settings compatibility.
param(
    [string]$GamePath = $(if ($env:ATOM_GAME_PATH) { $env:ATOM_GAME_PATH } else { "D:\Game\ATOM RPG Trudograd" }),
    [string]$DotnetSdk = "",
    [string]$OutDir = ""
)
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
if (-not $OutDir) { $OutDir = Join-Path $repo "dist" }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

if (-not $DotnetSdk) {
    $sdkRoot = "C:\Program Files\dotnet\sdk"
    if (Test-Path $sdkRoot) {
        $latest = Get-ChildItem $sdkRoot -Directory | Sort-Object Name -Descending | Select-Object -First 1
        if ($latest) { $DotnetSdk = $latest.FullName }
    }
}
if (-not $DotnetSdk) { throw "找不到 .NET SDK，请用 -DotnetSdk 指定包含 Roslyn\bincore\csc.dll 的 SDK 目录。" }
$csc = Join-Path $DotnetSdk "Roslyn\bincore\csc.dll"
if (-not (Test-Path $csc)) { throw "找不到 csc.dll: $csc" }

$m = Join-Path $GamePath "Trudograd_Win64_Data\Managed"
$core = Join-Path $GamePath "BepInEx\core"
$sources = Get-ChildItem (Join-Path $repo "modules\QoL") -Recurse -Filter *.cs | Select-Object -ExpandProperty FullName
if (-not $sources) { throw "modules\QoL 下没有找到 .cs 源文件。" }

$refNames = @(
    "mscorlib.dll","System.dll","System.Core.dll","AtomGame.dll",
    "UnityEngine.dll","UnityEngine.CoreModule.dll","UnityEngine.InputLegacyModule.dll",
    "UnityEngine.PhysicsModule.dll","UnityEngine.UI.dll"
)
$refs = @()
foreach ($r in $refNames) { $refs += "-r:$m\$r" }
$refs += "-r:$core\0Harmony.dll"
$refs += "-r:$core\BepInEx.dll"

$outFile = Join-Path $OutDir "Trudograd.QoL.dll"
$args = @($csc, "-nologo", "-t:library", "-langversion:latest", "-nostdlib+", "-noconfig", "-out:$outFile") + $refs + $sources
& dotnet @args
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $outFile)) { throw "Trudograd.QoL 编译失败。" }
$outpdb = [IO.Path]::ChangeExtension($outFile, ".pdb")
if (Test-Path $outpdb) { Remove-Item $outpdb -Force }
Write-Host ("Built: " + $outFile + " (" + (Get-Item $outFile).Length + " bytes)") -ForegroundColor Green
