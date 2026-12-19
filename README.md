# Trudograd QoL Suite

**English** | [简体中文](README.zh-CN.md)

A modular quality-of-life and optional enhancement suite for *ATOM RPG: Trudograd*.
The repository groups previously scattered small plugins by function, gives them one
set of documents and a single release process, and (in later versions) merges the
lightweight QoL features into one main plugin.

> Status: `0.1.0-dev` — local consolidation; version number and release tag are not finalized yet.
>
> This first stage groups the working modules and writes the documentation. The
> single-DLL merge, portable build scripts and release packaging are the next stage.

## Module groups

| Group | Directory | Modules | Notes |
|---|---|---|---|
| QoL | `modules/QoL/` | QuickItemTransfer, SkillStep, PriceCheck, NoRublePeriod, QuickConsole, ScoutsEye, SkillTweaks, PwaFuel, BeastTongue | Interface and convenience features; planned core of the merged plugin |
| Attachments | `modules/Attachments/` | AttachmentPlus, AttachmentFit | Attachment submodule: custom attachments/recipes plus fit-rule bypass |
| Perks | `modules/Perks/` | CraftingPerks (Perk Growth Tweaks) | Large progression rework; kept as its own submodule |
| Cheats | `modules/Cheats/` | ItemDuplicator, StatusTimer | Cheat group; install selectively |
| Minigames | `modules/Minigames/` | HighStakesBet, BlackjackTweaks, ABSGCheats | Minigame tweaks; optional, disabled by default |

## External comprehensive mods

`NeutronT` and `NuclearEdition` are **not** bundled as another miscellaneous group in
this suite. They are large standalone mods with their own patch sets and configs.
The suite treats them as optional external companions and documents safe coexistence
settings in [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md). Features that genuinely
belong to the general QoL categories can be extracted into the suite in later versions.

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Building](docs/BUILDING.md)
- [Compatibility](docs/COMPATIBILITY.md)
- [Roadmap](docs/ROADMAP.md)
- [Nexus Mods BBCode (English)](docs/NEXUS_BBCode.md) / [简体中文](docs/NEXUS_BBCode.zh-CN.md)
- [Wiki](wiki/Home.md)

## Installation (current stage)

Modules are still separate plugins at this stage:

```text
BepInEx\plugins\<Module>.dll
BepInEx\config\<module config>.cfg
```

See [Wiki/Installation](wiki/Installation.md) for details.

## Removed legacy/duplicate items

- `EagleEye` — replaced by `ScoutsEye`
- `ItemInfoPlus` — replaced by `PriceCheck`
- `QuickMove` — unfinished prototype; replaced by `QuickItemTransfer`
- `UnlimitedAttachmentSlot.dll.off` — third-party original DLL, removed

## Versioning

- Local consolidation version: `0.1.0-dev`
- Final version and Git tag are chosen after local confirmation.

## License

TBD before public release.
