# 界面功能

## 高亮与扫描辅助

配置节：`[Interface.HighlightEnhancements]`

- `SearchRadiusMultiplier`：高亮搜索半径倍数，默认 3。
- `ToggleInsteadOfHold`：ALT 改为切换高亮（默认开启）。
- `ShowToggleNotification` / `NotificationDurationSeconds`：切换时左下角定时提示。
- `ShowLivingCharacterNames`：高亮时为活体角色显示名称标签，不绘制轮廓。
- `ScannerWaveBrightness`：扫描光波亮度（0 关闭，10 原版，20 更亮）。
- `MuteScannerSound`：静音扫描仪循环嘀嘀声。
- `DoNotHighlightEmptyContainers` / `DoNotHighlightItems`：扫描模式下的空容器与物品过滤列表。
- `VerboseLogging`：调试日志。

上锁的箱子/门会以紫色轮廓高亮；扫描仪与装备状态联动。本模块已并入原 NuclearEdition 的锁定轮廓、扫描权重、扫描光波亮度、静音与过滤逻辑。

## 镜头跟随

配置节：`[Interface.CameraFollow]`

- `ToggleFollow`：`true` 时按一下跟随键切换镜头跟随，`false` 为原版按住跟随（默认 true）。

## 高亮交互辅助（World.InteractionAssist）

配置节：`[World.InteractionAssist]`

- `AutoOpenLockedContainersAndDoors`：高亮模式下自动尝试开锁，优先使用队友钥匙/开锁技能。
- `AutoUseVendingCoin`：高亮模式下点击汽水机自动使用背包中的核爆汽水硬币。

## 对话检定与选项提示

配置节：`[Interface.DialogueCheckDisplay]`（移植自 NuclearEdition，MIT，Albeoris）

- `DisplayMode`：0 不显示；1 色段；2 渐变；3 百分比；4 精确当前值/需求值（默认）。
- `SkillAbsoluteInaccuracy` / `SkillRelativeInaccuracyPercent`：技能检定误差。
- `StatAbsoluteInaccuracy`：主属性检定误差，默认 1。
- `ProbabilityLowThresholdPercent` / `ProbabilityHighThresholdPercent`：概率检定红/黄/绿阈值，默认 50 / 80。
- `EnableActionTagColors`：是否给行动/意图标签染色。
- `ActionTagColorRules`：`关键词=#RRGGBB;...` 规则，按优先级匹配。

支持对话、遭遇和故事/卡片式对话选项。

## 货币文本格式

配置节：`[Interface.CurrencyDisplay]`

- `TrimTrailingPeriod`：去掉价格末尾“。”，默认开启。

## 技能/属性步进调整

配置节：`[Interface.SkillStepAdjustment]`

- `ShiftClickStep`：Shift+点击一次调整的步长（默认 20）。
- `IncludeSkills`：作用于技能面板（默认开启）。
- `IncludeStats`：作用于属性面板（默认关闭）。

## 开发者控制台快捷键

配置节：`[Interface.ConsoleShortcut]`

- `ConsoleKey`：切换控制台按键，默认 `F10`。
- `ConsoleModifier`：修饰键，默认 `LeftControl`。
- `SkipPassword`：跳过控制台口令，默认开启。

## 右键面板操作（当前在 Economy.TraderTuning 中）

空白处右键关闭面板、右键退出按钮平仓等配置见 [Features-Economy](Features-Economy.md)。
