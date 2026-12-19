# External Integrations

This directory documents optional external mods that are **not** bundled in the suite.

## Policy

`NeutronT` and `NuclearEdition` are large standalone mod projects. Placing them into a
"miscellaneous" folder inside this suite would create a second mixed bag of features
and blur the suite's category boundaries. Therefore:

1. While the audit is in progress, they remain external optional plugins.
2. The suite documents safe coexistence settings.
3. Features from both projects are being audited and deduplicated for integration into
   their proper suite categories. NuclearEdition is MIT and can be ported with notice.
   NeutronT has no open-source license and its ReadMe restricts upload locations, so no
   NeutronT code/assets will be redistributed here without permission; behavior is
   reimplemented independently where possible. See `THIRD_PARTY_NOTICES.md`.

## Recommended coexistence settings

NeutronT config (`BepInEx\config\NeutronT.cfg`):

```ini
neutron.moveItemShortcuts = 0
neutron.activeInInventory = 0
neutron.showDialogNeeded = 0
```

## Future extraction candidates

- Dialog check display/coloring → QoL/Interface (coordinate with NuclearEdition features)
- Scanner-in-backpack / highlight → QoL/ScoutsEye area
- Move-item shortcuts / fast loot → QoL/Inventory area
