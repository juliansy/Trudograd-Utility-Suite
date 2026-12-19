# External Integrations

This directory documents optional external mods that are **not** bundled in the suite.

## Policy

`NeutronT` and `NuclearEdition` are large standalone mod projects. Placing them into a
"miscellaneous" folder inside this suite would create a second mixed bag of features
and blur the suite's category boundaries. Therefore:

1. They remain external optional plugins.
2. The suite documents safe coexistence settings.
3. Individual features that fit a general QoL category may be extracted into the suite
   in later versions, at which point the relevant external toggle should be disabled.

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
