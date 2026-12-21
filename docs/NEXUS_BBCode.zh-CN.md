[size=5][b]Trudograd Utility Suite（特鲁多格勒实用套件）[/b][/size]
[i]面向《ATOM RPG: Trudograd》的模块化体验优化与可选增强套件。[/i]

[size=4][b]概览[/b][/size]
面向《ATOM RPG: Trudograd》的单入口综合套件。主插件提供可分别开关的轻量体验优化；可选子模块以独立 DLL 形式随同一个压缩包提供。

[size=4][b]功能[/b][/size]
[b]主插件（Trudograd.UtilitySuite.dll）[/b]
[list]
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]高亮与扫描辅助[/url]：ALT 切换高亮、扩大搜索半径、扫描仪开关提示、活体角色名称标签、上锁物体轮廓、扫描光波/静音/过滤选项。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]镜头跟随[/url]：按住或切换镜头跟随键。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]高亮交互辅助[/url]：高亮模式下自动开锁、自动使用汽水机硬币。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]对话检定与选项提示[/url]：显示技能/属性当前值与需求值、成功率着色、行动标签配色。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]货币文本格式[/url]：去掉价格末尾的“。”。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]技能/属性步进调整[/url]：Shift+点击加减号一次调整指定步长。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Interface]开发者控制台快捷键[/url]：自定义控制台热键，可选跳过口令。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory]物品快捷移动[/url]：修饰键+点击移动指定数量或整叠物品。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Inventory]物品价值提示[/url]：物品说明追加价值行与堆叠单价。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Economy]商人与交易面板调整[/url]：讨价还价 200/250 效果增强、交易/容器面板右键平仓、空白处右键关闭面板。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment]动力装甲自动补油[/url]：按配置从背包燃料自动补充动力装甲燃料。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character]兽语者永久特质[/url]：让兽语者药剂效果永久化并显示为特质。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]爆弹牌操作增强[/url]：单击出牌、右键弃牌、无牌时自动结束回合。
[/list]

[b]可选子模块（独立 DLL，已包含在压缩包内）[/b]
[list]
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment]AttachmentFit.dll[/url]：解除配件武器适配限制、同类型槽位自动替换，并可选择补偿无效射击模式的命中惩罚。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Equipment]AttachmentPlus.dll[/url]：通过配置定义自定义配件与铸补配方。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Character]CraftingPerks.dll[/url]：调整成长公式、AP 能力、枪械学院、深口袋、射程、VIP 等。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Cheats]ItemDuplicator.dll[/url]：PgUp/PgDn + 点击物品进行倍增、减半、克隆或删除。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Cheats]StatusTimer.dll[/url]：PgUp/PgDn + 点击状态图标延长或缩短持续时间。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]HighStakesBet.dll[/url]：爆弹牌下注额重映射。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]BlackjackTweaks.dll[/url]：21 点对话小游戏点数调整。
[*][url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Features-Minigames]ABSGCheats.dll[/url]：海战鱼雷速度、发射间隔与敌船速度调整。
[/list]

[size=4][b]前置需求[/b][/size]
[list]
[*]《ATOM RPG: Trudograd》PC 版
[*][url=https://github.com/BepInEx/BepInEx]BepInEx[/url] 5.4.x x64（Mono）
[/list]

[size=4][b]安装方法[/b][/size]
[list=1]
[*]安装 [url=https://github.com/BepInEx/BepInEx]BepInEx[/url] 5 到游戏目录并先运行一次游戏。
[*]将压缩包解压到游戏根目录。压缩包已包含主插件和全部可选子模块 DLL，会放入 [code]BepInEx/plugins[/code]。
[*]启动游戏。主配置生成在 [code]BepInEx/config/TrudogradUtilitySuite.cfg[/code]，每个模块都有独立的 [code]Enabled[/code] 开关。
[/list]

[size=4][b]兼容性[/b][/size]
本套件已包含对话检定显示、锁定物体轮廓、扫描仪、镜头跟随、汽水机硬币与爆弹牌操作等功能，请不要同时安装外部的 Trudograd.NuclearEdition。
如果同时使用 [url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Compatibility]NeutronT[/url]，请在它的配置中关闭重叠功能：
[code]neutron.moveItemShortcuts = 0
neutron.activeInInventory = 0
neutron.showDialogNeeded = 0[/code]
更多说明见[url=https://github.com/juliansy/Trudograd-Utility-Suite/wiki/Compatibility]兼容性 Wiki 页面[/url]。

[size=4][b]说明[/b][/size]
作弊与小游戏模块为可选内容。使用作弊模块前，或移除附件/成长类子模块（AttachmentFit、AttachmentPlus、CraftingPerks）前，请备份存档，因为存档数据可能依赖这些模块。

[size=4][b]鸣谢[/b][/size]
Julian — 套件整理、模块开发与文档。
感谢[url=https://github.com/juliansy/Trudograd-Utility-Suite/blob/main/THIRD_PARTY_NOTICES.md]为本套件提供参考与灵感的社区项目及其作者[/url]。本项目并非简单搬运代码：我们在遵循原许可的前提下，针对当前游戏版本做了修复、适配、结构重组与持续优化。

[size=4][b]授权[/b][/size]
转载请注明作者并附原链接；请勿二次上传或分发修改后的构建。
