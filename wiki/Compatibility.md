# Compatibility

## NeutronT

When using overlapping features, set these in NeutronT's config:

```ini
neutron.moveItemShortcuts = 0
neutron.activeInInventory = 0
neutron.showDialogNeeded = 0
```

## NuclearEdition

NuclearEdition is the preferred dialog check display/coloring companion. Keep
`neutron.showDialogNeeded = 0` when both are used.

## Duplicate features

Do not run two mods that patch the same interaction path in the same way:

- QuickItemTransfer vs NeutronT move-item shortcuts
- ScoutsEye vs NeutronT scanner backpack option
- NuclearEdition dialog checks vs NeutronT dialog insertion
- NeutronT fast loot vs other fast-loot implementations

## Legacy modules

EagleEye, ItemInfoPlus, QuickMove and the third-party UnlimitedAttachmentSlot DLL are
removed; replace them with ScoutsEye, PriceCheck, QuickItemTransfer, and the Attachments
submodule respectively.
