# Changelog

## 1.0.4
- Performance: the language check while hovering an item is now cached for 0.5 s instead of doing a
  reflection read on every tooltip refresh.
## 1.0.3
- Fixed: in SHIFT compare mode both tooltips showed the same value (the inspected item's).
  The compared (equipped) pane now gets its own item from `ItemInfoWithCompareHUD.ShowItemInfo`.
## 1.0.2
- Fixed: on the first launch after installing, the value line used the built-in fallback language
  (Chinese) until the game language was toggled once. The plugin now reads the current language
  directly and refreshes as soon as it changes.
- Non-CJK languages now use half-width punctuation:  + "Value: 45 rub. (each 2 x 25)" + .
- Added Italian and Portuguese word sets (previously fell back to Chinese).

## 1.0.1
- The value line is now highlighted with a colour: gold  + "#FFD54A" +  by default, configurable
  or disableable via  + "CostColor" + .
- Shows unit price and stack size when the stack is larger than one:
   + "Value: 260 rub. (each 2 x 130)" + .
- Added the custom label option  + "CostLabel" + .

## 1.0.0
- Initial release: appends the real value ( + "Item.GetCost()" + ) to every item tooltip,
  with automatic language detection.


