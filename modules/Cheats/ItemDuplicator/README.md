# Item Duplicator 1.1.0

按住修饰键 + 左键点击物品格子修改数量。

| 按键 | 作用 |
| --- | --- |
| PgUp + 左键 | 堆叠物数量 ×Multiplier；单个物品（数量 1）克隆 Multiplier 份进背包 |
| PgDn + 左键 | 堆叠物数量减半（向下取整，最少 1）；单个物品直接删除 |

与 Status Timer 使用同一套 PgUp/PgDn 逻辑，但挂在不同的 UI（状态图标 vs 物品格子），互不冲突。

## 配置

`BepInEx\config\com.julian.itemduplicator.cfg`

- `IncreaseKey`（默认 PageUp）/ `DecreaseKey`（默认 PageDown）
- `Multiplier`（默认 2）、`MaxCount`（默认 999999）
- `AllowDelete`（默认 true）：PgDn 删除数量为 1 的物品
- `OnlyLeftButton`、`Verbose`

## 注意

- 删除通过 `Character.RemoveItem` 处理，已装备物品也能删；
- 任务物品没有可靠标记，**删除前请存档**。
