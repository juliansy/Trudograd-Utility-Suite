# Trudograd Utility Suite（特鲁多格勒实用套件）

[English](https://github.com/juliansy/Trudograd-Utility-Suite/blob/main/README.md) | **简体中文**

面向《ATOM RPG: Trudograd》的单入口综合体验优化 mod。使用 [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.x x64（Mono）。

## 功能一览（每项详见 Wiki）

### 界面
- [**高亮与扫描辅助**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#高亮与扫描辅助)：ALT 切换高亮、放大搜索半径、扫描仪开关提示、活体角色名称标签、锁定轮廓与扫描光波/静音/过滤。
- [**镜头跟随**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#镜头跟随)：镜头跟随键可设为按住或切换。
- [**高亮交互辅助**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#高亮交互辅助worldinteractionassist)：高亮模式下自动开锁、自动使用汽水机硬币。
- [**对话检定与选项提示**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#对话检定与选项提示)：选项显示技能/属性当前值与需求值、按成功率着色、行动标签配色。
- [**货币文本格式**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#货币文本格式)：去掉价格末尾的“卢布。”。
- [**技能/属性步进调整**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#技能属性步进调整)：按住 Shift 点击加减号一次调整可配置步长。
- [**开发者控制台快捷键**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface#开发者控制台快捷键)：自定义快捷键开关控制台并可跳过口令。

### 物品
- [**物品快捷移动**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory#物品快捷移动)：主/次修饰键移动可配置数量，整叠移动；装备槽和制作槽默认不生效。
- [**物品价值提示**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory#物品价值提示)：物品说明追加价值行与堆叠单价。

### 经济与角色
- [**商人与交易面板调整**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Economy#商人与交易面板调整)：讨价还价 200/250 效果增强、交易/容器面板右键平仓、空白右键关闭面板。
- [**动力装甲自动补油**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment#动力装甲自动补油)：按配置从背包燃料自动补充动力装甲燃料。
- [**兽语者永久特质**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character#兽语者永久特质)：让兽语者药剂效果永久化并作为特质显示。

### 可选子模块（独立 DLL，已随发布包一起提供）
- [**配件规则与自定义配件**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment#配件规则与自定义配件)：`AttachmentRules` / `CustomAttachments`。
- [**成长调整**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character#成长调整)：`ProgressionTuning`（原 CraftingPerks / Perk Growth Tweaks）。
- [**作弊组**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Cheats)：`ItemDuplication`、`StatusDurationControl`。
- [**小游戏**](https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames)：Bombagan（爆弹牌）赌注与操作增强、21 点、海战修改。

## 安装与使用

1. 安装 [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.x x64 并先运行一次游戏；
2. 把 `Trudograd.UtilitySuite.dll` 和需要的子模块 DLL 放入 `BepInEx\plugins`（发布包已包含全部子模块 DLL，可整体解压覆盖）；
3. 启动游戏，主配置在 `BepInEx\config\TrudogradUtilitySuite.cfg`；
4. 每个模块都有 `Enabled` 开关，单独关闭或出错不会影响其他模块。

完整快捷键、配置项和排错说明见 [Wiki](https://github.com/juliansy/Trudograd-Utility-Suite/wiki)。

## 参考与致谢

本模组参考了 **NeutronT**（WhatIsSol）与 **NuclearEdition**（Albeoris）等社区前辈的优秀设计与思路。本项目并非简单搬运代码：在尊重原作者许可的前提下，我们针对当前游戏版本进行了修复与适配，重构了模块结构，并持续优化配置、健壮性与兼容性，让这些功能能够在新的游戏版本中更稳定地运行。NuclearEdition 采用 MIT 许可，NeutronT 的使用遵循其原 ReadMe 限制与作者授权；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 许可

MIT — 见 [LICENSE](LICENSE)。

## 开发者文档

架构、构建、功能审计与路线图见 [docs/dev/](docs/dev/FEATURE_AUDIT.md)。
