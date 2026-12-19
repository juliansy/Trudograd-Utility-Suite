# Compatibility

## External comprehensive mods

### NeutronT

`NeutronT` is a large patch collection. Use these settings to avoid double-handling when
the corresponding features are handled by this suite or other mods:

```ini
neutron.moveItemShortcuts = 0
neutron.activeInInventory = 0
neutron.showDialogNeeded = 0
```

- `moveItemShortcuts`: disable NeutronT's move-item shortcuts when using
  `QuickItemTransfer`.
- `activeInInventory`: NeutronT scanner-in-backpack option; keep off unless desired.
- `showDialogNeeded`: disable NeutronT's dialog chance insertion when using
  `NuclearEdition`'s dialog coloring/check display.

### NuclearEdition

Use `NuclearEdition` for dialog check values/coloring and related condition fixes. If
both `NuclearEdition` and `NeutronT` are installed, set `neutron.showDialogNeeded = 0`
to avoid conflicting text insertion.

## Known overlap matrix

| Feature area | Modules | Guidance |
|---|---|---|
| Move item shortcuts | QuickItemTransfer, NeutronT | Keep only one active (`neutron.moveItemShortcuts = 0` for NeutronT) |
| Scanner / highlight | ScoutsEye, NeutronT.activeInInventory, NuclearEdition | Avoid enabling duplicate scanner/backpack or highlight modes |
| Dialog check display | NuclearEdition, NeutronT.showDialogNeeded | Disable NeutronT dialog insertion when NuclearEdition is active |
| Quick loot | NeutronT fastLOOT | Only one fast-loot code path should be active |
| Attachment rules | AttachmentFit, AttachmentPlus | Designed to work together as the attachments submodule |
| Legacy mods | EagleEye, ItemInfoPlus, QuickMove | Removed from `_mods`; use ScoutsEye/PriceCheck/QuickItemTransfer |

## Mods that are intentionally not bundled

- `UnlimitedAttachmentSlot` — third-party original, removed
- `NeutronT` / `NuclearEdition` — external optional plugins, not vendored in this repo
