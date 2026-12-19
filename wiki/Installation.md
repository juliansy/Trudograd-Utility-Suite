# Installation

## Requirements

- *ATOM RPG: Trudograd* on PC
- BepInEx 5.4.x x64 (Mono build)

## Steps

1. Install BepInEx into the game directory and launch the game once so that BepInEx
   creates `BepInEx\plugins` and `BepInEx\config`.
2. Copy the desired module DLLs into `BepInEx\plugins`.
3. Start the game.
4. Optional modules may generate config files under `BepInEx\config`; edit them only
   while the corresponding module is not the only way to recover settings.

## Removing a module

Delete its DLL from `BepInEx\plugins`; optionally delete its config file from
`BepInEx\config`.

## Save safety

Cheat modules (`ItemDuplicator`, `StatusTimer`) and attachment/perk reworks can affect
save data. Back up saves before first use.
