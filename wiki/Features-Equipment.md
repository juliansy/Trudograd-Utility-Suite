# 装备功能

## 动力装甲自动补油

配置节：`[Equipment.PowerArmorFuel]`

- `AutoRefuelWhenFuelIsLow`：燃料不足时自动补油。
- `ShowRefuelMessage`：在左下角日志显示消耗与补入量。
- `CheckIntervalSeconds` / `MaxLitersPerRefill`：检查间隔与单次补油上限。
- `CategoryPriorityOrder` / `ItemConsumptionOrder`：类别与单物品消耗顺序。
- `EnableOilFuel`、`EnableAlcoholFuel`、`EnablePowderFuel`、`EnableWoodFuel`、`EnablePaperFuel`：启用哪些燃料类别。
- `OilItemNames` 等五组列表：各类别物品原型名。
- `OilLitersPerItem` 等与 `PerItemLitersOverrides`：补油换算率与按物品覆盖值。

## 配件规则与自定义配件（可选子模块）

- `AttachmentFit`：解除配件“只能装特定武器”的限制；同类型槽位自动替换旧配件；无效射击模式的命中修正可配置补偿/忽略/转换。独立 DLL。
- `AttachmentPlus`：通过 `BepInEx\config\AttachmentPlus\attachments.ini` 定义自定义配件与铸补配方；示例见仓库 `modules/Attachments/AttachmentPlus/examples/attachments.ini`；F8 发放、CSV 导出等调试工具。
