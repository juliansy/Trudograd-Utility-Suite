# Architecture V2 — Single Entry, Modules, Category Config

Status: initial framework implemented under `src/Trudograd.UtilitySuite/`.

## Core

- `Core/SuitePlugin.cs` — the single BepInEx entry (`com.julian.trudogradutilitysuite`).
  Creates the main config `BepInEx/config/TrudogradUtilitySuite.cfg` and registers modules.
- `Core/SuiteModule.cs` — module base: `Section`, `DisplayName`, `Enabled`, `OnEnable`,
  `OnDisable`, `OnUpdate`. Each module gets its own Harmony ID:
  `Trudograd.UtilitySuite.<Category>.<Module>`.
- `Core/ModuleManager.cs`:
  - binds config per module in try/catch;
  - initializes each enabled module in try/catch and logs a startup summary;
  - on a module failure, logs `[TUS] [Section] 初始化失败，已隔离` and unpatches only that
    module's Harmony ID, leaving other modules working;
  - `OnUpdate` exceptions are caught per module and logged once;
  - `Enabled` changes can enable/disable a module live using `SettingChanged`.

## Config layout

Main file: `BepInEx/config/TrudogradUtilitySuite.cfg`

```ini
[Interface.CurrencyDisplay]
Enabled = true
TrimTrailingPeriod = true

[Interface.SkillStepAdjustment]
Enabled = true
ShiftClickStep = 20
IncludeSkills = true
IncludeStats = false

[Interface.ConsoleShortcut]
Enabled = true
ConsoleKey = F10
ConsoleModifier = LeftControl
SkipPassword = true
```

Data-heavy modules keep separate files under
`BepInEx/config/TrudogradUtilitySuite/<Category>/`.

## Migrated modules (first batch)

| Section | Source module | Status |
|---|---|---|
| `Interface.CurrencyDisplay` | NoRublePeriod | implemented in src |
| `Interface.SkillStepAdjustment` | SkillStep | implemented in src |
| `Interface.ConsoleShortcut` | QuickConsole | implemented in src |
| `Interface.HighlightEnhancements` | ScoutsEye | implemented in src |
| `Inventory.QuickItemTransfer` | QuickItemTransfer | implemented in src |
| `Inventory.ItemValueTooltip` | PriceCheck | implemented in src |
| `Equipment.PowerArmorFuel` | PwaFuel | implemented in src |
| `Character.PermanentBeastTongue` | BeastTongue | implemented in src |
| `Economy.TraderTuning` | SkillTweaks (currently also carries panel right-click actions; split pending) | implemented in src |
| `Interface.DialogueCheckDisplay` | NuclearEdition dialog formatter (MIT, Albeoris) | implemented in src |
| `Interface.CameraFollow` | NuclearEdition camera follow toggle (MIT, Albeoris) | implemented in src |
| `World.InteractionAssist` | NuclearEdition locked auto-open, key-in-inventory, vending coin (MIT, Albeoris) | implemented in src |
| `Minigames.BombaganTweaks` | NuclearEdition Bombagan click/discard/auto-end (MIT, Albeoris) | implemented in src |

The remaining legacy modules under `modules/QoL/` still use the transitional merged
`Trudograd.QoL.dll` build until they are migrated in later batches.

Build:

```powershell
pwsh .\scripts\build-suite.ps1 -GamePath "D:\Game\ATOM RPG Trudograd"
```

## Local load verification (2026-12-20)

Installed `dist/Trudograd.UtilitySuite.dll` (0.2.0) into the game plugins folder with
the old transitional `Trudograd.QoL.dll` removed. Startup log reported:

```text
[Info   :   BepInEx] Loading [Trudograd Utility Suite 0.2.0]
[TUS] [Interface.CurrencyDisplay] enabled
[TUS] [Interface.SkillStepAdjustment] enabled
[TUS] [Interface.ConsoleShortcut] enabled
[TUS] [Interface.HighlightEnhancements] enabled
[TUS] [Inventory.QuickItemTransfer] enabled
[TUS] [Inventory.ItemValueTooltip] enabled
[TUS] [Equipment.PowerArmorFuel] enabled
[TUS] [Character.PermanentBeastTongue] enabled
[TUS] [Economy.TraderTuning] enabled
[TUS] 启动摘要: 成功 9，禁用 0，失败 0
```

Note: BepInEx requires a numeric plugin version; `0.2.0-dev` is rejected as invalid, so
the BepInPlugin version is currently `0.2.0`.

After adding `Interface.DialogueCheckDisplay`, a second local run with the external
`Trudograd.NuclearEdition.dll` temporarily removed reported 10 modules enabled and
0 failed:

```text
[Interface.DialogueCheckDisplay] loaded (mode=4, stat inaccuracy=1, action tags=True)
[TUS] 启动摘要: 成功 10，禁用 0，失败 0
```

Config file `BepInEx/config/TrudogradUtilitySuite.cfg` was generated and contains the
`ActionTagColorRules` value intact. The external NuclearEdition DLL was restored
after the test; avoid running both dialog modules together until the remaining
NuclearEdition features are ported and the external plugin is retired.

After porting the remaining NuclearEdition patches (locked outline/lockpick,
scanner wave/sound/filter, camera follow, vending coin, Bombagan), the external
`Trudograd.NuclearEdition.dll`/`.pdb` were moved to
`_mods/_qol_standalone_backup/retired.*` and removed from the game's plugins.
Local run with the unified DLL only reported:

```text
[World.InteractionAssist] loaded (autoOpen=True, vendingCoin=True, patches=7/0)
[Minigames.BombaganTweaks] loaded (clickOnce=True, rightDiscard=True)
[TUS] 启动摘要: 成功 13，禁用 0，失败 0
```

User-specific scanner settings were migrated from the retired NuclearEdition config:
`ScannerWaveBrightness = 2`, `MuteScannerSound = true`, `ToggleFollow = true`,
`AutoOpenLockedContainersAndDoors = true`, `AutoUseVendingCoin = true`.
