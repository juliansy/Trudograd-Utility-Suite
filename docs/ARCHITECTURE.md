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

### Stage 1 (implemented in 0.1.0)

- Repo is the source of truth and modules are organized by category.
- QoL modules are compiled together into `Trudograd.QoL.dll` from
  `modules/QoL/*/*.cs` by `scripts/build-qol.ps1`.
- Each QoL feature remains a `BaseUnityPlugin` with its own GUID and config file
  (existing config files are preserved); Harmony patch classes are restricted to the
  module's own namespace so a merged DLL does not double-apply other modules' patches.
- Submodules remain separate DLLs built by their existing module build scripts.

### Stage 2 (next)

- Consolidate QoL configs into one unified config (with migration notes), add feature
  switches, extract shared utilities, and make all module build scripts portable.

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
