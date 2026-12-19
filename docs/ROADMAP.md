# Roadmap

## 0.1.0 (current)

- Create local repository and organize modules by category.
- Remove legacy/duplicate plugins.
- Standardize README, Nexus BBCode, wiki and architecture documents.
- Merge QoL modules into a single `Trudograd.QoL.dll` and verify plugin loading in game.
- Provide staging/package script for QoL + submodules.

## 0.2.0

- Unified QoL configuration with feature switches and config migration.
- Parameterized, portable build scripts for all submodules.

## 0.3.0

- Package Attachments submodule (AttachmentPlus + AttachmentFit) and Perks submodule.
- Add Cheats and Minigames as optional groups (disabled by default).
- Automated release ZIP and changelog generation.

## 0.1.x / 1.0

- Local in-game verification of every module.
- Documentation polish (Nexus/wikis, screenshots, config references).
- Stable release tagging and GitHub release.

## External integration direction

- Keep NeutronT/NuclearEdition optional and external.
- Extract features that naturally belong to QoL/Interface over time:
  - dialog check display and scanner/highlight behavior;
  - item movement shortcuts and fast loot;
  - font/UI scaling if it becomes a first-party feature.
