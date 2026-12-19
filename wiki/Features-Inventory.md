# 物品功能

## 物品快捷移动

配置节：`[Inventory.QuickItemTransfer]`

- `PrimaryMoveModifier` / `PrimaryMoveCount`：主快捷移动修饰键与数量（默认 LeftControl ×1）。
- `SecondaryMoveModifier` / `SecondaryMoveCount`：次快捷移动修饰键与数量（默认 RightControl ×5）。
- `StackMoveModifier`：整叠移动修饰键（默认 LeftShift）。
- `PlainLeftClickMovesPrimary`：普通左键也按主数量移动（会改变原版拖拽手感）。
- `AllowOnEquipmentSlots` / `AllowInCraftingSlots`：是否允许在装备槽/制作槽使用（默认关闭）。
- `ClickSuppressSeconds`：快捷移动后吞掉后续点击的时间窗口。

## 物品价值提示

配置节：`[Inventory.ItemValueTooltip]`

- `ShowValueLine`：追加价值行。
- `ValueLabel`：自定义前缀；留空跟随游戏语言。
- `ShowUnitPriceForStacks`：堆叠时显示单价与数量。
- `ValueLineColor`：颜色 `#RRGGBB`，留空不染色。
