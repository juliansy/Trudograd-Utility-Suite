# Configuration

Each module uses a BepInEx config file under `BepInEx\config`. The current stage keeps
per-module config files; the merged plugin will consolidate them in a later version.

## Notes

- Boolean options accept `true`/`false`.
- Hotkeys use Unity `KeyCode` names (for example `F8`, `LeftControl`, `PageUp`).
- After editing a config, restart the game unless the module documents otherwise.
- Submodule specific configs:
  - `AttachmentPlus`: `BepInEx\config\AttachmentPlus\attachments.ini`
    (example in `modules/Attachments/AttachmentPlus/examples/attachments.ini`);
  - `CraftingPerks`: config under `BepInEx\config` plus reference table in
    `modules/Perks/CraftingPerks/docs/PerkGrowthTweaks-对照表.md`.

## QuickItemTransfer

Left click modifier, right click modifier, stack modifier, and slot filters are
configurable. Set modifiers to `None` to disable them.

## ScoutsEye

Contains highlight radius multiplier, Alt toggle, notification duration, and living-name
display options. Scanner/highlight interactions depend on other installed mods.

## AttachmentPlus

`attachments.ini` defines custom attachments: `Template`, `ShortName`, `Description`,
`Effects`, `StatModifiers`, `Requirements`, `Fits`, `MinSkillMount`, `Cost`, `Enabled`
and `Aliases`.

## AttachmentFit

`IgnoreWeaponFit`, `ReplaceSameType`, and unused-mode CTH compensation are configurable.

## Cheats

`ItemDuplicator` and `StatusTimer` are intentionally grouped under Cheats. Install and
enable them only if you want those shortcuts.
