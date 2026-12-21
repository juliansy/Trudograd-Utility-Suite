[size=5][b]Trudograd Utility Suite[/b][/size]
[i]Modular quality-of-life and optional enhancements for ATOM RPG: Trudograd.[/i]

[size=4][b]Overview[/b][/size]
A single-entry utility suite for ATOM RPG: Trudograd. The main plugin provides lightweight quality-of-life features with per-module switches; optional submodules ship as separate DLLs in the same archive.

[size=4][b]Features[/b][/size]
[b]Main plugin (Trudograd.UtilitySuite.dll)[/b]
[list]
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]Highlight &amp; scanner assistance[/url]: Alt-toggle highlight, wider search radius, scanner toggle notice, living-character name labels, locked-object outline, scanner wave/sound/filter options.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]Camera follow[/url]: hold or toggle camera follow.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]Highlight interaction assist[/url]: auto-open locked doors/containers and auto-use the vending coin in highlight mode.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]Dialogue checks &amp; answer hints[/url]: show current/required skill or attribute values, chance coloring, and action-tag colors.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]Currency text[/url]: removes the trailing full stop from ruble prices.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]Skill/attribute step adjustment[/url]: Shift-click +/- changes by a configurable step.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]Console shortcut[/url]: configurable hotkey for the developer console, optional password skip.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory]Quick item transfer[/url]: modifier-click to move configurable counts or the whole stack.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory]Item value tooltip[/url]: adds a value line and stack unit price to item tooltips.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Economy]Trader &amp; panel tuning[/url]: stronger Barter 200/250 effects, right-click liquidation on trader/container panels, right-click blank-area close.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment]Power armor fuel[/url]: automatically refuels power armor from configured inventory fuel.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character]Permanent Beast Tongue[/url]: makes the Beast Tongue potion effect permanent and trait-based.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]Bombagan (card) play tweaks[/url]: click-once play, right-click discard, auto round end.
[/list]

[b]Optional submodules (separate DLLs, included in the archive)[/b]
[list]
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment]AttachmentFit.dll[/url]: removes attachment weapon-fit restrictions, auto-replaces same-slot attachments, and optionally compensates unused firing-mode accuracy penalties.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment]AttachmentPlus.dll[/url]: config-driven custom attachments and crafting recipes.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character]CraftingPerks.dll[/url]: configurable growth formulas, AP abilities, Gunsmith, Deep Pockets, range and VIP adjustments.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Cheats]ItemDuplicator.dll[/url]: PgUp/PgDn + click to duplicate, halve, clone or delete items.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Cheats]StatusTimer.dll[/url]: PgUp/PgDn + click a status icon to extend or shorten its duration.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]HighStakesBet.dll[/url]: Bombagan bet remapping.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]BlackjackTweaks.dll[/url]: 21-point dialog minigame tweaks.
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]ABSGCheats.dll[/url]: sea-battle torpedo speed, fire interval and enemy ship speed tweaks.
[/list]

[size=4][b]Requirements[/b][/size]
[list]
[*]ATOM RPG: Trudograd (PC)
[*][url=https://github.com/BepInEx/BepInEx]BepInEx[/url] 5.4.x x64 (Mono)
[/list]

[size=4][b]Installation[/b][/size]
[list=1]
[*]Install [url=https://github.com/BepInEx/BepInEx]BepInEx[/url] 5 into the game folder and run the game once.
[*]Extract the archive into the game root. It already contains the main plugin and all optional submodule DLLs; they will be placed under [code]BepInEx/plugins[/code].
[*]Start the game. The main config is created at [code]BepInEx/config/TrudogradUtilitySuite.cfg[/code]; each module has its own [code]Enabled[/code] switch.
[/list]

[size=4][b]Compatibility[/b][/size]
This suite already includes the dialog-check, locked-outline, scanner, camera-follow, vending-coin and Bombagan features, so do not install an external Trudograd.NuclearEdition alongside it.
If you use [url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Compatibility]NeutronT[/url], disable overlapping features in its config:
[code]neutron.moveItemShortcuts = 0
neutron.activeInInventory = 0
neutron.showDialogNeeded = 0[/code]
See the [url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Compatibility]compatibility wiki page[/url] for details.

[size=4][b]Notes[/b][/size]
Cheat and minigame modules are optional. Back up your saves before using cheat modules or before removing attachment/growth submodules (AttachmentFit, AttachmentPlus, CraftingPerks), as save data may depend on them.

[size=4][b]Credits[/b][/size]
Julian — suite organization, module development and documentation.
Thanks to the authors of [url=https://github.com/juliansy/Trudograd-Utility-Suite/blob/main/THIRD_PARTY_NOTICES.md]the community projects this suite draws inspiration from[/url]. This project does more than copy code: it adapts, fixes, restructures and improves these ideas for current game versions under the original licenses.

[size=4][b]Permissions[/b][/size]
Please ask before reuploading or redistributing modified builds.
