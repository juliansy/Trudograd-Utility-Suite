# Changelog

## 1.3.3
- 修复与 `MoveItemHUD.Show` 的交互：同一次 `DoConsoleAction` 期间若出现第二次 `Show`
  调用（多面板分支/重复派发），直接吞掉，避免原版 `Show` 对单件物品的自动移动再次执行，
  造成 Ctrl+左键移 2 个、Ctrl+右键移 6 个、单件残留 -1 等问题。
- 同一帧对同一槽位的重复 `OnPointerDown` 只处理一次。

## 1.3.2
- The click-swallow window is now configurable (`[Mouse] SuppressWindow`, default 0.4 s).
  It is set to `now + window` on every handled press, so it never accumulates: it expires
  exactly N seconds after the last modifier-click.
## 1.3.1
- Fixed: clicking the same item repeatedly with `Ctrl` held was counted by Unity as a double click
  and fell through to the vanilla quantity slider. Click events are now swallowed for a short window
  after a handled press.
## 1.3.0
- Crafting slots (ingredient/product/attachment slots, locations 10-14 and 23-24) are now excluded
  by default: the crafting screen has its own quantity rules and a forced count there is more
  confusing than helpful. Set `EnableInCrafting = true` to opt in.
## 1.2.0
- Modifier-clicks are now ignored on equipment slots (weapon, off-hand, cap, armour, mask, belt,
  attachments) unless `EnableOnEquipment = true` is set. Previously a Ctrl/Shift click there
  would unequip the item through the vanilla double-click path.
## 1.1.0
- Input is now handled on pointer-down instead of pointer-click. This fixes:
  - stacks being doubled / single items being duplicated when moving;
  - a drag ghost flashing after a modifier-click;
  - `Ctrl + Right click` being swallowed by the item context menu.
- The quantity slider is intercepted before it is shown, so no leftover action can run twice.
- Renamed from *Quick Move* to *Quick Item Transfer* (the old name did not say what was moving).

## 1.0.0
- Initial release: Shift + Left = whole stack, Ctrl + Left = one item,
  Ctrl + Right = configurable amount (default 5), double click unchanged.



