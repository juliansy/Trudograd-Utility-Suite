# Architecture

## Goals

- One repository for all first-party small mods and submodules.
- Clear functional categories instead of a miscellaneous "everything" bucket.
- One documentation and release process.
- Incrementally merge lightweight QoL plugins into a single main plugin.
- Keep large or risky functionality as optional submodules.

## Repository layout

```text
modules/
  QoL/            Interface / inventory / info / progress / survival convenience modules
  Attachments/    AttachmentPlus + AttachmentFit (attachment submodule)
  Perks/          CraftingPerks / Perk Growth Tweaks (progression submodule)
  Cheats/         ItemDuplicator, StatusTimer
  Minigames/      HighStakesBet, BlackjackTweaks, ABSGCheats
integrations/     Policy and notes for external mods (not bundled)
docs/             README-facing documentation, Nexus templates, architecture
wiki/             Extended user/developer wiki sources
scripts/          Build and packaging helpers
```

## Planned plugin architecture

### Stage 1 (current)

Each module keeps its existing single-file plugin source and build script. The repo
is the source of truth and the module list is organized by category. Build scripts are
still development-machine oriented (see `BUILDING.md`).

### Stage 2

- Merge QoL modules into `Trudograd.QoL` (one BepInEx plugin, one config).
- Split source into feature files under `src/QoL/Modules/<Feature>/`.
- Add enable switches and preserve old config migration notes.
- Provide shared utilities for logging, localization trimming, inventory access, etc.

### Stage 3

- Keep `Attachments`, `Perks`, `Cheats` and `Minigames` as separate optional plugin
  assemblies or optional build targets under the same solution.
- Unified release ZIP with clear folders/BBCode documentation.

## Category boundaries

- **QoL**: convenience, readability, economy interaction, accessory shortcuts.
- **Attachments**: attachment creation/recipes and fit/replacement rules.
- **Perks**: growth formulas and progression reworks.
- **Cheats**: explicit non-QoL shortcuts such as duplication and timer manipulation.
- **Minigames**: card/sea battle rule tweaks.

## External comprehensive mods

`NeutronT` and `NuclearEdition` are not part of the core architecture. They are optional
external companions with their own patch sets. The suite documents coexistence settings
and may later extract individual general-purpose features into QoL modules.
