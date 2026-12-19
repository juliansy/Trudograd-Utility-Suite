# Trudograd Utility Suite

**English** | [简体中文](https://github.com/juliansy/Trudograd-Utility-Suite/blob/main/README.zh-CN.md)

A single-entry quality-of-life and optional enhancement suite for *ATOM RPG: Trudograd*.
Requires [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.x x64 (Mono).

## Features (details in the Wiki)

### Interface
- [**Highlight Enhancements**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#高亮与扫描辅助) — Alt toggle highlight, expanded search radius, scanner toggle notification, living-character name labels, locked outlines, scanner wave/sound/filtering.
- [**Camera Follow**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#镜头跟随) — hold or toggle camera follow key.
- [**Highlight Interaction Assist**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#高亮交互辅助worldinteractionassist) — auto-open locks and auto-use vending coin in highlight mode.
- [**Dialogue Check Display**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#对话检定与选项提示) — show current/required skill or attribute values, chance coloring, and action-tag colors.
- [**Currency Display**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#货币文本格式) — remove the trailing full stop from ruble prices.
- [**Skill Step Adjustment**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#技能属性步进调整) — Shift-click +/- adjusts by a configurable step.
- [**Console Shortcut**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#开发者控制台快捷键) — configurable hotkey for the developer console, optional password skip.

### Inventory, Economy & Character
- [**Quick Item Transfer**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory#物品快捷移动) — primary/secondary modifiers move configurable counts; stack modifier moves all.
- [**Item Value Tooltip**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory#物品价值提示) — adds a value line and stack unit price to item tooltips.
- [**Trader Tuning**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Economy#商人与交易面板调整) — stronger Barter 200/250 effects, right-click liquidation on trader/container panels, right-click blank-area close.
- [**Power Armor Fuel**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment#动力装甲自动补油) — automatically refuels power armor from configured inventory fuel.
- [**Permanent Beast Tongue**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character#兽语者永久特质) — makes the Beast Tongue potion effect permanent/trait-based.

### Optional submodules (separate DLLs, included in the release package)
- [**Attachment Rules / Custom Attachments**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment#配件规则与自定义配件) — `AttachmentRules` / `CustomAttachments`.
- [**Progression Tuning**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character#成长调整) — `CraftingPerks.dll`: configurable growth formulas, AP abilities, Gunsmith, Deep Pockets, range and VIP adjustments.
- [**Cheats**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Cheats) — Item Duplication, Status Duration Control.
- [**Minigames**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames) — Bombagan (card) bets and play enhancements, blackjack, sea battle tweaks.

## Installation & usage

1. Install [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.x x64 and run the game once.
2. Copy `Trudograd.UtilitySuite.dll` and any desired submodule DLLs into `BepInEx\plugins` (the release package already includes all submodule DLLs; extract it over the game folder).
3. Start the game. The main config is `BepInEx\config\TrudogradUtilitySuite.cfg`.
4. Every module has an `Enabled` switch; a failing or disabled module does not affect others.

See the [Wiki](https://github.com/juliansy/Trudograd-Utility-Suite/wiki) for hotkeys, config options and troubleshooting.

## Credits and thanks

This project references community predecessors such as **NeutronT** (WhatIsSol) and
**NuclearEdition** (Albeoris). It is not a simple code copy: with respect for the original
authors' licenses, we have adapted and fixed these ideas for the current game version,
reorganized them into a modular architecture, and continue improving configuration,
robustness and compatibility so these features run reliably on current builds.
NuclearEdition is MIT-licensed; NeutronT usage follows its original ReadMe restrictions and
the author's permission. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## License

MIT — see [LICENSE](LICENSE).

## Developer docs

See [docs/dev/](docs/dev/FEATURE_AUDIT.md) for architecture, building, audit and roadmap.
