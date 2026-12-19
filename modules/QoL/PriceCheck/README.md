# Price Check

**Know what your loot is really worth.**

Price Check is a lightweight BepInEx plugin for *ATOM RPG: Trudograd* that appends the actual value of an item to its tooltip — no more guessing whether that dusty cassette is worth carrying back to town.

---

## Features

- Adds a **Value** line to every item tooltip (inventory, containers, shops, ground items).
- Uses the game's own `Item.GetCost()`, so the number reflects **stack size, quality and installed attachments**, not a hard-coded base price.
- Shows **total price plus unit price** when the stack is larger than one:
  ```
  7.62x39mm Ammo
  Value: 260 rub. (each 2 × 130)
  ```
- **Automatic language switching** — reads the game language on startup and follows live language changes in the options menu.
  Chinese / English / Russian / German / French / Spanish / Polish are recognised; anything else falls back to Chinese.

## Installation

1. Install **BepInEx 5.4.x (x64, Mono)** into the game folder (`D:\...\ATOM RPG Trudograd`).
2. Run the game once so BepInEx generates its folders, then close it.
3. Copy `PriceCheck.dll` into `BepInEx\plugins\`.
4. Start the game. Item tooltips now include the value line.

No other mods or dependencies are required.

## Configuration

Generated at first launch: `BepInEx\config\com.julian.pricecheck.cfg`

| Key | Default | Description |
| --- | --- | --- |
| `Tooltip.ShowCost` | `true` | Master switch for the value line. |
| `Tooltip.CostLabel` | *(empty)* | Override the label. Empty = follow game language. |
| `Tooltip.ShowUnitPrice` | `true` | Show unit price when the stack is larger than 1. |
| `Debug.Verbose` | `false` | Diagnostic logging. |

## Requirements

- ATOM RPG: Trudograd (Steam / GOG, current version)
- BepInEx 5.4.23.x, 64-bit (Mono build — **not** the IL2CPP build)

## Compatibility

- Client-side only; safe to add to an existing save.
- Does not alter item stats, prices or save data — it only appends text to a tooltip.
- Because the number comes from `GetCost()`, other mods that change item prices are reflected automatically.

## Notes

- The value shown is the item's **base value**, i.e. what the game uses before a merchant's buy/sell multiplier. Barter skill discounts are not applied to this line.
- If a specific UI (e.g. a compare panel from another mod) does not show the line, please report the screen in the Posts tab.

## Credits

- **ColonelRVH / ATOM Team** — the game.
- **BepInEx & HarmonyX** — the modding framework.
- Built by **Julian**.

---

# 中文说明

**Price Check（物品价值显示）**

在物品说明末尾追加一行实际价值，背包、容器、商店、地面物品的悬浮说明都会显示。

- 数值取自游戏自身的 `Item.GetCost()`，所以会随**堆叠数量、品质、已装改装件**变化；
- 堆叠大于 1 时同时显示总价与单价：`价值：260 卢布（单价 2 × 130）`；
- 自动跟随游戏语言，支持中/英/俄/德/法/西/波，其余语言回退中文；
- 纯客户端改动，不修改存档与物品数据。

**安装**：装好 BepInEx 5.4.x（x64 Mono），把 `PriceCheck.dll` 放进 `BepInEx\plugins\` 即可。

**配置**：`BepInEx\config\com.julian.pricecheck.cfg`

| 项 | 默认 | 说明 |
| --- | --- | --- |
| `ShowCost` | `true` | 价值行总开关 |
| `CostLabel` | 空 | 自定义前缀，留空则跟随语言 |
| `ShowUnitPrice` | `true` | 堆叠 >1 时显示单价 |
| `Verbose` | `false` | 调试日志 |
