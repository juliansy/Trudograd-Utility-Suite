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

## Build one module

```powershell
pwsh .\modules\QoL\PriceCheck\build.ps1
```

## Build all modules (helper)

```powershell
pwsh .\scripts\build-all.ps1
```

The helper simply invokes each module's `build.ps1`; it assumes the game and SDK paths
are configured in those scripts (current stage).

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
