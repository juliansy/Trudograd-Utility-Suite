# 配置说明

主插件统一使用 `BepInEx\config\TrudogradUtilitySuite.cfg`，每个模块按配置节划分，并包含一个 `Enabled` 开关。子模块使用各自的 BepInEx 配置文件。

## 基本规则

- 布尔值填写 `true` / `false`。
- 快捷键使用 Unity `KeyCode` 名称，例如 `F8`、`LeftControl`、`PageUp`，详见 [Unity KeyCode 文档](https://docs.unity3d.com/ScriptReference/KeyCode.html)。
- 修改配置后需要重启游戏，除非对应模块页面另有说明。
- 某个模块配置错误或被禁用时，不影响其他模块运行。

## 各模块配置节

| 模块 | 配置节 | 详细说明 |
| --- | --- | --- |
| 高亮与扫描辅助 | `[Interface.HighlightEnhancements]` | [界面功能](Features-Interface.md#高亮与扫描辅助) |
| 镜头跟随 | `[Interface.CameraFollow]` | [界面功能](Features-Interface.md#镜头跟随) |
| 对话检定与选项提示 | `[Interface.DialogueCheckDisplay]` | [界面功能](Features-Interface.md#对话检定与选项提示) |
| 货币文本格式 | `[Interface.CurrencyDisplay]` | [界面功能](Features-Interface.md#货币文本格式) |
| 技能/属性步进调整 | `[Interface.SkillStepAdjustment]` | [界面功能](Features-Interface.md#技能属性步进调整) |
| 开发者控制台快捷键 | `[Interface.ConsoleShortcut]` | [界面功能](Features-Interface.md#开发者控制台快捷键) |
| 物品快捷移动 | `[Inventory.QuickItemTransfer]` | [物品功能](Features-Inventory.md#物品快捷移动) |
| 物品价值提示 | `[Inventory.ItemValueTooltip]` | [物品功能](Features-Inventory.md#物品价值提示) |
| 商人与交易面板调整 | `[Economy.TraderTuning]` | [经济与交易](Features-Economy.md#商人与交易面板调整) |
| 动力装甲自动补油 | `[Equipment.PowerArmorFuel]` | [装备功能](Features-Equipment.md#动力装甲自动补油) |
| 兽语者永久特质 | `[Character.PermanentBeastTongue]` | [角色与成长](Features-Character.md#兽语者永久特质) |
| 高亮交互辅助 | `[World.InteractionAssist]` | [界面功能](Features-Interface.md#高亮交互辅助worldinteractionassist) |
| 爆弹牌操作增强 | `[Minigames.BombaganTweaks]` | [小游戏](Features-Minigames.md) |

## 子模块配置

- `AttachmentPlus`：`BepInEx\config\AttachmentPlus\attachments.ini` 定义自定义配件与铸补配方。
- `AttachmentFit`、`CraftingPerks`、`ItemDuplicator`、`StatusTimer`、`HighStakesBet`、`BlackjackTweaks`、`ABSGCheats`：首次运行后在 `BepInEx\config` 生成各自的 BepInEx 配置文件。
- 成长调整的完整配置对照见仓库：`modules/Perks/CraftingPerks/docs/PerkGrowthTweaks-对照表.md`。
