# Building

## Prerequisites

- .NET SDK 8 (or compatible Roslyn `csc.dll`)
- .NET Framework reference assemblies or the game's `Managed` directory
- *ATOM RPG: Trudograd* installed with BepInEx 5.4.x (x64)
- Game assemblies under `Trudograd_Win64_Data\Managed`
- BepInEx core assemblies under `BepInEx\core`

## Current build scripts

Each module currently has its own `build.ps1` next to its `.cs` file. These scripts:

1. locate `csc.dll` from the .NET SDK;
2. reference the game's managed assemblies;
3. compile the module DLL;
4. copy it into `BepInEx\plugins`.

At this stage the scripts still contain machine-specific paths such as
`D:\Game\ATOM RPG Trudograd` and the SDK version path. Before a public release they
should be parameterized with environment variables / script parameters.

## Build merged QoL plugin

```powershell
pwsh .\scripts\build-qol.ps1 -GamePath "D:\Game\ATOM RPG Trudograd"
```

This compiles all `modules/QoL/*/*.cs` into `dist/Trudograd.QoL.dll` (the script
auto-detects the latest .NET SDK under `C:\Program Files\dotnet\sdk` if `-DotnetSdk`
is not passed; `ATOM_GAME_PATH` env var can replace `-GamePath`).

## Package release stage

```powershell
pwsh .\scripts\package.ps1 -GamePath "D:\Game\ATOM RPG Trudograd" -Zip
```

Stages `dist/Trudograd.QoL-<version>/BepInEx/plugins/` with the merged QoL DLL and
submodule DLLs from the local install (or `.off` variants), plus README files, example
`attachments.ini`, and optionally a ZIP.

## Build one module (submodules)

```powershell
pwsh .\modules\QoL\PriceCheck\build.ps1
```

## Build all modules (helper)

```powershell
pwsh .\scripts\build-all.ps1
```

The helper builds merged QoL first, then invokes each submodule's `build.ps1`; it
assumes the game and SDK paths are configured in those scripts (current stage).

## Configuration and assets

- BepInEx generates `.cfg` files from plugin defaults on first run.
- `AttachmentPlus` also uses `BepInEx\config\AttachmentPlus\attachments.ini`;
  an example is in `modules/Attachments/AttachmentPlus/examples/`.
- `CraftingPerks` reference table is in `modules/Perks/CraftingPerks/docs/`.

## Release packaging (planned)

The planned package script will produce:

```text
Trudograd.QoL.vX.Y.Z.zip
  BepInEx/plugins/...
  README.md / README.zh-CN.md
  CHANGELOG.md
```

Until packaging is automated, build output stays local and is verified in game before
tagging a release.
