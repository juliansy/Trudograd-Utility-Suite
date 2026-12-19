# Trudograd Utility Suite（特鲁多格勒实用套件）

[English](README.md) | **简体中文**

面向《ATOM RPG: Trudograd》的单入口综合体验优化 mod。使用 BepInEx 5.4.x x64（Mono）。

## 功能一览（每项详见 Wiki）

### 界面
- **高亮与扫描辅助**：ALT 切换高亮、放大搜索半径、扫描仪开关提示、活体角色名称标签。→ [功能说明](wiki/Features-Interface.md#高亮与扫描辅助)
- **镜头跟随**：Tab/跟随键可设为按住或切换。→ [功能说明](wiki/Features-Interface.md#镜头跟随)
- **高亮交互辅助**：自动开锁、自动使用汽水机硬币。→ [功能说明](wiki/Features-Interface.md#高亮交互辅助worldinteractionassist)
- **对话检定与选项提示**：选项显示技能/属性当前值与需求值、按成功率着色、行动标签配色。→ [功能说明](wiki/Features-Interface.md#对话检定与选项提示)
- **货币文本格式**：去掉价格末尾的“卢布。”。→ [功能说明](wiki/Features-Interface.md#货币文本格式)
- **技能/属性步进调整**：按住 Shift 点击加减号一次调整可配置步长。→ [功能说明](wiki/Features-Interface.md#技能属性步进调整)
- **开发者控制台快捷键**：自定义快捷键开关控制台并可跳过口令。→ [功能说明](wiki/Features-Interface.md#开发者控制台快捷键)

### 物品
- **物品快捷移动**：主/次修饰键移动可配置数量，整叠移动；装备槽和制作槽默认不生效。→ [功能说明](wiki/Features-Inventory.md#物品快捷移动)
- **物品价值提示**：物品说明追加价值行与堆叠单价。→ [功能说明](wiki/Features-Inventory.md#物品价值提示)

### 经济
- **商人与交易面板调整**：讨价还价 200/250 效果增强、交易/容器面板右键平仓、空白右键关闭面板。→ [功能说明](wiki/Features-Economy.md#商人与交易面板调整)

### 装备与角色
- **动力装甲自动补油**：按配置从背包燃料自动补充动力装甲燃料。→ [功能说明](wiki/Features-Equipment.md#动力装甲自动补油)
- **兽语者永久特质**：让兽语者药剂效果永久化并作为特质显示。→ [功能说明](wiki/Features-Character.md#兽语者永久特质)

### 可选子模块（独立 DLL）
- **配件规则与自定义配件**：`AttachmentRules` / `CustomAttachments`。→ [功能说明](wiki/Features-Equipment.md#配件规则与自定义配件)
- **成长调整**：`ProgressionTuning`（原 CraftingPerks / Perk Growth Tweaks）。→ [功能说明](wiki/Features-Character.md#成长调整)
- **作弊组**：`ItemDuplication`、`StatusDurationControl`。→ [功能说明](wiki/Features-Cheats.md)
- **小游戏**：纸牌下注、21 点、海战修改。→ [功能说明](wiki/Features-Minigames.md)
- **爆弹牌操作增强**（主程序内）：单击出牌、右键弃牌、自动结束回合。→ [功能说明](wiki/Features-Minigames.md)

## 安装与使用

1. 安装 BepInEx 5.4.x x64 并先运行一次游戏；
2. 把 `Trudograd.UtilitySuite.dll` 和需要的子模块 DLL 放入 `BepInEx\plugins`；
3. 启动游戏，主配置在 `BepInEx\config\TrudogradUtilitySuite.cfg`；
4. 每个模块都有 `Enabled` 开关，单独关闭或出错不会影响其他模块。

完整快捷键、配置项和排错说明见 [Wiki](wiki/Home.md)。

## 参考与修复声明

本项目参考并整合了 **NeutronT**（WhatIsSol）与 **NuclearEdition**（Albeoris）的优秀思路。原 mod 包含陈旧、已废弃或未完成的代码，本项目针对新版本游戏做了修复、优化与模块化重写。NuclearEdition 采用 MIT 许可，NeutronT 的代码使用遵循其原 ReadMe 限制与作者授权；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 许可

MIT — 见 [LICENSE](LICENSE)。

## 开发者文档

架构、构建、功能审计与路线图见 [docs/dev/](docs/dev/FEATURE_AUDIT.md)。
