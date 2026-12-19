# Quick Item Transfer

**Transfer items in a click — no long mouse drags, no quantity slider.**

Quick Item Transfer is a small BepInEx plugin for *ATOM RPG: Trudograd*. In vanilla, moving an item means one of two things: a long drag across the screen, or a double click that opens a quantity slider. This plugin **adds** direct shortcuts so you rarely have to do either:

- **no long drag.** With a modifier held, the item moves where you click — no more holding a stack and travelling from your backpack to the barter panel.
- **no slider.** One, five or a whole stack is decided by the key you already hold, not by a confirmation window.

The original controls are untouched: dragging still drags, double click still opens the slider.

---

## Controls

```
Shift + Left click     move the whole stack
Ctrl  + Left click     move 1 item
Ctrl  + Right click    move 5 items (configurable, all if fewer)
Double click           vanilla behaviour (whole stack + slider)
Left click             vanilla behaviour (drag and drop)
```

Works in the barter window, containers and corpses, your backpack and teammate inventories.

## Why it feels native

The plugin does not reimplement transfers. It reuses the game's own move pipeline and only stops the quantity slider from appearing:

- weight limits and overweight warnings still apply;
- illegal trade checks still apply (red-marked items stay illegal);
- destination rules, stacking and sorting behave exactly as in vanilla;
- transfer sounds and UI refresh are the game's own.

## Requirements

- [BepInEx 5.4.x (x64)](https://github.com/BepInEx/BepInEx/releases)

## Installation

1. Install BepInEx into the game folder first and run the game once.
2. Copy `QuickItemTransfer.dll` into `BepInEx\plugins\`.
3. Optional: edit `BepInEx\config\com.julian.quickitemtransfer.cfg`.

## Configuration

```ini
[Mouse]
PlainLeftMovesOne = false   # true = plain left click moves 1 item (breaks drag & drop)
EnableRightClickAmount = true
RightClickAmount = 5        # items moved by Ctrl + Right click
EnableOnEquipment = false   # weapon/armour/attachment slots: keep vanilla double-click
EnableInCrafting = false    # crafting ingredient slots: keep vanilla behaviour
[Debug]
Verbose = false
```

`PlainLeftMovesOne` is off by default on purpose: a plain left click starts a drag in vanilla, so enabling it trades drag & drop for one-click transfer.

`EnableOnEquipment` and `EnableInCrafting` are off by default too. On equipment slots a modifier-click would unequip the item through the vanilla double-click path, and in the crafting screen the recipe decides how many units are needed — forcing a count there is more confusing than helpful.

## Notes

- The slider is skipped only for the combinations above; double click still opens it.
- Existing saves are unaffected — the plugin only overrides mouse input.
- Compatible with other UI and inventory mods; it patches input handling, not the inventory itself.
- Tested on the Steam version, patch 1.05.

## Changelog

See `CHANGELOG.md`.


