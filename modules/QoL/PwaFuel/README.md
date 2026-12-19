# PWA Fuel Service

自动为动力装甲补充燃料，并允许把油料以外的可燃物当燃料用。

## 原版数据（来自 AtomGame.dll）

| 项 | 值 |
| --- | --- |
| 燃料存储 | 实体值 `PWA_Fuel`（写在装甲实体上） |
| 容量 | 7 L 基础 / 10、12、15 L 随燃料罐配件 |
| 消耗 | 0.15 L/h 基础，夜视 +0.05，护盾 +0.5 |
| 原版燃料物品 | 原型 `fuel`（中文「汽油」） |

原版加油完全由对话数据驱动（`PWAFuelFitInsideNode` / `PWAAddFuelNode`），代码里没有"燃料类型"的概念。

## 机制

挂在 `PowerArmorSettings.ScrollTime`（世界时间推进时扣油）之后，每秒最多检查一次：

1. 读 `PWA_Fuel` 与 `GetMaxFuel`；
2. 低于 `ThresholdPercent`%（或见底且开了 `RefillWhenEmpty`）才开始补；
3. 按 `Priority` 顺序逐类翻背包，按 `Rates` 换算成升，边消耗边补，补满即停。

## 配置

`BepInEx\config\com.julian.pwafuel.cfg`

`ini
[Fuel]
AutoRefuel = true
ThresholdPercent = 30
RefillWhenEmpty = true
Priority = oil,alcohol,powder,wood,paper

[Sources]
UseOil = true
UseAlcohol = true
UsePowder = false
UseWood = false
UsePaper = false

[Protos]
Oil = fuel
Alcohol = alcohol,moonshine,vodka,wine
Powder = powder,gunpowder
Wood = wood,log,firewood
Paper = paper,wastepaper

[Rates]
OilPerUnit = 1        # 1 罐 = 1 L
AlcoholPerUnit = 0.2  # 5 瓶 = 1 L
PowderPerUnit = 0.1   # 10 份 = 1 L
WoodPerUnit = 0.33    # 3 根 = 1 L
PaperPerUnit = 0.05   # 20 张 = 1 L

[Debug]
DumpInventory = false
Verbose = false
`

`DumpInventory = true` 后打开一次背包，日志会列出背包里每个物品的
`原型名 | 单重(kg) | 数量 | 价值`，可用来校准 `Protos` 与 `Rates`。

## 已知限制

- 只在世界时间推进时检查，战斗中不会补；
- 会**真实消耗**物品；
- 容量仍由装甲附件决定。
