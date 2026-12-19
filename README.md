# Trudograd Utility Suite

**English** | [简体中文](README.zh-CN.md)

A single-entry quality-of-life and optional enhancement suite for *ATOM RPG: Trudograd*.
Requires BepInEx 5.4.x x64 (Mono).

## Features (details in the Wiki)

### Interface
- **Highlight Enhancements** — Alt toggle highlight, expanded search radius, scanner toggle notification, living-character name labels. → [Details](wiki/Features-Interface.md#highlight-enhancements)
- **Camera Follow** — hold or toggle camera follow key. → [Details](wiki/Features-Interface.md#镜头跟随)
- **Highlight Interaction Assist** — auto-open locks, auto-use vending coin. → [Details](wiki/Features-Interface.md#高亮交互辅助worldinteractionassist)
- **Dialogue Check Display** — show current/required skill or attribute values, chance coloring, and action-tag colors. → [Details](wiki/Features-Interface.md#dialogue-check-display)
- **Currency Display** — remove the trailing full stop from ruble prices. → [Details](wiki/Features-Interface.md#currency-display)
- **Skill Step Adjustment** — Shift-click +/- adjusts by a configurable step. → [Details](wiki/Features-Interface.md#skill-step-adjustment)
- **Console Shortcut** — configurable hotkey for the developer console, optional password skip. → [Details](wiki/Features-Interface.md#console-shortcut)

### Inventory
- **Quick Item Transfer** — primary/secondary modifiers move configurable counts; stack modifier moves all. → [Details](wiki/Features-Inventory.md#quick-item-transfer)
- **Item Value Tooltip** — adds a value line and stack unit price to item tooltips. → [Details](wiki/Features-Inventory.md#item-value-tooltip)

### Economy
- **Trader Tuning** — stronger Barter 200/250 effects, right-click liquidation on trader/container panels, right-click blank-area close. → [Details](wiki/Features-Economy.md#trader-tuning)

### Equipment & Character
- **Power Armor Fuel** — automatically refuels power armor from configured inventory fuel. → [Details](wiki/Features-Equipment.md#power-armor-fuel)
- **Permanent Beast Tongue** — makes the Beast Tongue potion effect permanent/trait-based. → [Details](wiki/Features-Character.md#permanent-beast-tongue)

### Optional submodules (separate DLLs)
- **Attachment Rules / Custom Attachments** → [Details](wiki/Features-Equipment.md#attachment-rules--custom-attachments)
- **Progression Tuning** (formerly CraftingPerks / Perk Growth Tweaks) → [Details](wiki/Features-Character.md#progression-tuning)
- **Cheats**: Item Duplication, Status Duration Control → [Details](wiki/Features-Cheats.md)
- **Minigames**: card bets, blackjack, sea battle → [Details](wiki/Features-Minigames.md)
- **Bombagan Tweaks** (in main plugin) — click-once play, right-click discard, auto round end. → [Details](wiki/Features-Minigames.md)

## Installation & usage

1. Install BepInEx 5.4.x x64 and run the game once.
2. Copy `Trudograd.UtilitySuite.dll` and any desired submodule DLLs into `BepInEx\plugins`.
3. Start the game. The main config is `BepInEx\config\TrudogradUtilitySuite.cfg`.
4. Every module has an `Enabled` switch; a failing or disabled module does not affect others.

See the [Wiki](wiki/Home.md) for hotkeys, config options and troubleshooting.

## Credits and fixes

This project references and integrates ideas from **NeutronT** (WhatIsSol) and
**NuclearEdition** (Albeoris). The original mods contain outdated, abandoned or incomplete
code; this project adapts, fixes and reorganizes these features for current game versions.
NuclearEdition is MIT-licensed; NeutronT code usage follows its original ReadMe restrictions
and author permission. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## License

MIT — see [LICENSE](LICENSE).

## Developer docs

See [docs/dev/](docs/dev/FEATURE_AUDIT.md) for architecture, building, audit and roadmap.
