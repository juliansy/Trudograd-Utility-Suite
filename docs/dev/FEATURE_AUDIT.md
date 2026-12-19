# Feature Audit and Module Map (Planning)

Status: working design document for the single-entry refactor. This file is developer
documentation, not the user README.

## Naming and configuration rules

- Module IDs use `Category.EnglishFunctionName`; names describe user-visible behavior,
  not legacy plugin names.
- Config keys are descriptive PascalCase phrases. Do not encode adjustable numeric defaults
  in key names (for example use `PrimaryMoveCount`, not `OneItemMoveCount`).
- Each module has `Enabled` under its own section; complex data formats keep separate files.
- Skill and attribute step adjustments are an **interface** convenience, not a character
  mechanics category: `[Interface.SkillStepAdjustment]`.

Example for item transfer:

```ini
[Inventory.QuickItemTransfer]
Enabled = true
PrimaryMoveModifier = LeftControl
PrimaryMoveCount = 1
SecondaryMoveModifier = RightControl
SecondaryMoveCount = 5
StackMoveModifier = LeftShift
```

## Category map

| Category | Modules (planned IDs) | Legacy/source |
|---|---|---|
| Interface | `Interface.HighlightEnhancements`, `Interface.DialogueCheckDisplay`, `Interface.CurrencyDisplay`, `Interface.ConsoleShortcut`, `Interface.PanelRightClickActions`, `Interface.CameraControls`, `Interface.FontAndScaling`, `Interface.SkillStepAdjustment` | ScoutsEye, NuclearEdition, NoRublePeriod, QuickConsole, SkillTweaks parts, NeutronT camera/font, SkillStep |
| Inventory | `Inventory.QuickItemTransfer`, `Inventory.ItemValueTooltip`, `Inventory.UnloadAllWeapons` | QuickItemTransfer, PriceCheck, NeutronT unload-all |
| Economy | `Economy.TraderTuning` | SkillTweaks barter/restock |
| Character | `Character.PermanentBeastTongue`, `Character.ProgressionTuning`, `Character.StartingDistinctions`, `Character.SkillPerkTuning` | BeastTongue, CraftingPerks, NeutronT distinction/skill changes |
| Equipment | `Equipment.AttachmentRules`, `Equipment.CustomAttachments`, `Equipment.PowerArmorFuel` | AttachmentFit, AttachmentPlus, PwaFuel |
| World | `World.FastLoot`, `World.EncounterTweaks`, `World.CompanionTweaks`, `World.GroupSkillUsage`, `World.LockInformation` | NeutronT / NuclearEdition features after dedupe |
| Combat | `Combat.CombatLog`, `Combat.AttackTweaks` | NeutronT / NuclearEdition |
| Minigames | `Minigames.CardGameBets`, `Minigames.Blackjack`, `Minigames.SeaBattle` | HighStakesBet, BlackjackTweaks, ABSGCheats |
| Cheats | `Cheats.ItemDuplication`, `Cheats.StatusDurationControl` | ItemDuplicator, StatusTimer |

## NeutronT ReadMe feature inventory (for audit)

Source: original `ReadMe-NeutronT.txt` (Game-Version 1.056, Mod-Version 0.003).

| NeutronT feature | Planned category | Overlaps | License/notes |
|---|---|---|---|
| Starting distinctions | Character.StartingDistinctions | — | Reimplement after audit |
| Skill adjustments (Gambling/Lock picking/Technology/Tinkering) | Character.SkillPerkTuning | CraftingPerks? | Reimplement after audit |
| `neutron.showNeeded`: dialog checks | Interface.DialogueCheckDisplay | NuclearEdition | Keep single implementation |
| `neutron.showNeeded`: lock level log | World.LockInformation | NuclearEdition lock highlight | Merge |
| `neutron.showNeeded`: pickpocket alertness / trader Barter level | Interface / Economy display | — | Reimplement |
| `neutron.enhancedCombatLog` | Combat.CombatLog | — | Reimplement |
| Camera controls (`cameracontrols`) | Interface.CameraControls | NuclearEdition camera follow fix | Dedupe |
| Hover item name, locked red highlight | Interface | NuclearEdition/ScoutsEye | Dedupe |
| Ctrl single / Alt half move shortcuts | Inventory.QuickItemTransfer | QuickItemTransfer | Dedupe |
| Ctrl+Shift unload all weapons | Inventory.UnloadAllWeapons | — | Reimplement |
| Scanner works in inventory | Equipment / Interface | ScoutsEye | Reimplement or drop if unified highlight handles it |
| Fast loot combined enemy inventory | World.FastLoot | — | Reimplement from behavior |
| Group skills usage | World.GroupSkillUsage | — | Reimplement |
| Inventory font size increase | Interface.FontAndScaling | — | Reimplement |
| Disable hunger | Character/World survival | — | Reimplement separately |

## NuclearEdition feature inventory

NuclearEdition is MIT (Albeoris). It can be ported with attribution and license notice.
Candidate features to integrate:

- Dialog chance/check value display, condition traversal fixes, stat checks and action tag
  coloring → `Interface.DialogueCheckDisplay`;
- Locked container/door highlighting → `World.LockInformation` / `Interface`;
- Scanner and camera-follow fixes → Interface/World after dedupe with ScoutsEye;
- Other general patches after reviewing what overlaps with our existing modules.

## Legacy module mapping

| Legacy module | Target module |
|---|---|
| QuickItemTransfer | Inventory.QuickItemTransfer |
| SkillStep | Interface.SkillStepAdjustment |
| PriceCheck | Inventory.ItemValueTooltip |
| NoRublePeriod | Interface.CurrencyDisplay |
| QuickConsole | Interface.ConsoleShortcut |
| ScoutsEye | Interface.HighlightEnhancements |
| SkillTweaks (barter/restock) | Economy.TraderTuning |
| SkillTweaks (right-click close/liquidate) | Interface.PanelRightClickActions |
| PwaFuel | Equipment.PowerArmorFuel |
| BeastTongue | Character.PermanentBeastTongue |
| AttachmentFit | Equipment.AttachmentRules |
| AttachmentPlus | Equipment.CustomAttachments |
| CraftingPerks | Character.ProgressionTuning |
| ItemDuplicator | Cheats.ItemDuplication |
| StatusTimer | Cheats.StatusDurationControl |
| HighStakesBet | Minigames.CardGameBets |
| BlackjackTweaks | Minigames.Blackjack |
| ABSGCheats | Minigames.SeaBattle |
