# Changelog

## 1.10.0
- Performance: dropped the global `Localization.Localize` hook entirely. The trait text is now
  written into the game's static localisation dictionary when strings load, so the hottest
  function in the game is no longer wrapped at all.
## 1.9.4
- Performance: the Localize postfix no longer allocates a string on every call (it used to build
  `"perks." + id` for each localization lookup in the game). Keys are now cached and the cached
  title/description are only rebuilt when the language changes.
## 1.9.3
- Owner resolution rewritten: the character is taken from `Effect.Apply`'s target instead of
  `FindObjectsOfType<Character>` (Character is not a Unity object, so the old lookup always
  returned 0 and the trait fell back to the player).
## 1.9.2
- The Beast Tongue row is now cloned for every character sheet instance (player and teammates),
  instead of only the first one that loaded. Teammate sheets therefore get the entry too.
- Added verbose diagnostics for owner resolution.
## 1.9.1
- Fixed: the display trait was always written to the player character. It is now resolved from the
  `ZooMan` instance that actually turned active, so teammates who drink the potion get the trait too.
## 1.9.0
- New: drinking the potion prints a localized onomatopoeia line in the game log screen
  (`哼唧、渣渣、嘶嘶……`). Configurable via `[Chat] LogToChat` / `ChatLine`.
## 1.8.0
- Fixed: on first launch the trait text used the fallback language; the plugin now reads the game's current language directly and refreshes when it changes.

## 1.7.0
- Trait name now uses the game's own wording for the effect in every language.
- Description rewritten (dropped the explanatory tail).

## 1.5.0
- Performance: removed the per-frame EndTime hook that caused stutter after drinking the potion.
- Localization: text is now returned by intercepting Localization.Localize, so no dictionary surgery is needed.

## 1.4.0
- The trait row is cloned from an existing one and rendered in the character sheet.

## 1.2.0
- Added a display-only trait entry, hidden status bar icon, permanent effect.

## 1.0.0
- Initial release.








