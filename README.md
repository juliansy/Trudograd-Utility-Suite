# Trudograd Utility Suite

**English** | [简体中文](README.zh-CN.md)

A modular quality-of-life and optional enhancement suite for *ATOM RPG: Trudograd*.
The repository groups previously scattered small plugins by function, gives them one
set of documents and a single release process, and (in later versions) merges the
lightweight QoL features into one main plugin.

> Status: `0.1.0` initial build — locally built and verified; final Git tag/release is set at push time.
>
> The QoL group is now compiled into one `Trudograd.QoL.dll` containing 9 feature plugins.
> Each feature keeps its original GUID and config file name, so existing configs continue
> to work. Attachments, Perks, Cheats and Minigames are packaged as separate submodule DLLs.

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

Copy the contents of the release `BepInEx/plugins` folder into the game directory:

```text
BepInEx\plugins\Trudograd.QoL.dll
BepInEx\plugins\<submodule>.dll
BepInEx\config\<module config>.cfg
```

See [Wiki/Installation](wiki/Installation.md) for details.

## Removed legacy/duplicate items

- `EagleEye` — replaced by `ScoutsEye`
- `ItemInfoPlus` — replaced by `PriceCheck`
- `QuickMove` — unfinished prototype; replaced by `QuickItemTransfer`
- `UnlimitedAttachmentSlot.dll.off` — third-party original DLL, removed

## Versioning

- Initial version: `0.1.0` (verified locally: all QoL modules load from the merged DLL)
- Git tag and GitHub Release are set during the push stage.

## License

MIT — see [LICENSE](LICENSE). Third-party attributions and Neutron/NeutronT
redistribution status are documented in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
