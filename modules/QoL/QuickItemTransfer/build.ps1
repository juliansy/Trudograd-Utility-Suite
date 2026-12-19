# 编译 QuickItemTransfer.dll（用 .NET SDK 自带的 Roslyn，直接引用游戏自己的程序集）
$ErrorActionPreference = "Stop"

$csc  = "C:\Program Files\dotnet\sdk\8.0.428\Roslyn\bincore\csc.dll"
$m    = "D:\Game\ATOM RPG Trudograd\Trudograd_Win64_Data\Managed"
$core = "D:\Game\ATOM RPG Trudograd\BepInEx\core"
$plug = "D:\Game\ATOM RPG Trudograd\BepInEx\plugins"

$args = @(
  $csc, "-nologo", "-t:library", "-langversion:latest", "-nostdlib+", "-noconfig",
  "-out:QuickItemTransfer.dll",
  "-r:$m\mscorlib.dll", "-r:$m\System.dll", "-r:$m\System.Core.dll",
  "-r:$m\UnityEngine.dll", "-r:$m\UnityEngine.CoreModule.dll",
  "-r:$m\UnityEngine.UI.dll", "-r:$m\UnityEngine.InputLegacyModule.dll", "-r:$m\AtomGame.dll",
  "-r:$core\BepInEx.dll", "-r:$core\0Harmony.dll",
  "QuickItemTransfer.cs"
)

Push-Location $PSScriptRoot
try {
  & dotnet $args
  if ($LASTEXITCODE -ne 0) { throw "编译失败" }
  try {
    Copy-Item -LiteralPath "QuickItemTransfer.dll" -Destination $plug -Force -ErrorAction Stop
    Write-Output "编译并安装完成 -> $plug\QuickItemTransfer.dll"
  } catch {
    Copy-Item -LiteralPath "QuickItemTransfer.dll" -Destination "$plug\QuickItemTransfer.dll.new" -Force
    Write-Output "编译完成，但游戏正在运行、DLL 被占用。已放到 $plug\QuickItemTransfer.dll.new，关掉游戏后改名即可。"
  }
} finally {
  Pop-Location
}




