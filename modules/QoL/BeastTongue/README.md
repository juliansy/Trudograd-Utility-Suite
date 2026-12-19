# Beast Tongue Trait

**Keep the beast tongue — and let it live in your character sheet.**

A small BepInEx plugin for *ATOM RPG: Trudograd* that turns the temporary "Beast Tongue" effect from the animal potion into a permanent trait.

---

## What it does

The animal potion grants *Beast Tongue* for one in-game hour. This plugin keeps the effect forever and moves it out of the buff bar into your character sheet:

- the effect **never expires** — no re-drinking every hour;
- the status bar **icon is hidden**;
- a **Beast Tongue** entry appears in your trait list, with a description in your game's language;
- the trait name uses the game's own wording, so it always matches your language;
- prints a localized onomatopoeia line ("Oink, chirp, hiss…") in the game log screen when the potion is drunk;
- works with **any source** that grants the effect (Animal Interaction Potion, Beast Tongue Potion), for the player and for teammates.

## Requirements

- [BepInEx 5.4.x (x64)](https://github.com/BepInEx/BepInEx/releases)

## Installation

1. Install BepInEx into the game folder first and run the game once.
2. Copy `BeastTongue.dll` into `BepInEx\plugins\`.
3. Optional: edit `BepInEx\config\com.julian.beasttongue.cfg`.

## Configuration

```ini
[BeastTongue]
Permanent = true        # effect never expires
HideStatusIcon = true   # hide the status bar icon
TraitTitle =            # empty = use the game's own name
TraitDesc =             # empty = use the built-in localized text

[Debug]
Verbose = false
```

## Languages

The trait description ships in Chinese, English, Russian, German, French, Spanish, Polish, Italian and Portuguese. It follows the language selected in the game options.

## Notes

- The trait entry is display-only: it does not alter stats, checks or any other gameplay values.
- Existing saves are safe. Removing the plugin removes the extra entry with it.
- Tested on the Steam version, patch 1.05.

## Changelog

See `CHANGELOG.md`.



