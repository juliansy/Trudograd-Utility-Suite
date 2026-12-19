[size=5][b]Trudograd Utility Suite（特鲁多格勒实用套件）[/b][/size]
[i]面向《ATOM RPG: Trudograd》的模块化体验优化与可选增强套件。[/i]

[size=4][b]概览[/b][/size]
本套件将原本分散的小型体验优化 mod 与可选子模块集中整理。当前为模块化开发阶段，
可按需安装单个模块；后续版本会把轻量 QoL 功能合并为主插件。

[size=4][b]模块分类[/b][/size]
[list]
[*][b]QoL[/b]：QuickItemTransfer、SkillStep、PriceCheck、NoRublePeriod、QuickConsole、ScoutsEye、SkillTweaks、PwaFuel、BeastTongue
[*][b]Attachments（配件子模块）[/b]：AttachmentPlus、AttachmentFit
[*][b]Perks（成长子模块）[/b]：CraftingPerks / Perk Growth Tweaks
[*][b]Cheats（作弊分组）[/b]：ItemDuplicator、StatusTimer
[*][b]Minigames（小游戏）[/b]：HighStakesBet、BlackjackTweaks、ABSGCheats（按需）
[/list]

[size=4][b]前置需求[/b][/size]
[list]
[*]《ATOM RPG: Trudograd》PC 版
[*]BepInEx 5.4.x x64（Mono）
[/list]

[size=4][b]安装方法[/b][/size]
[list=1]
[*]安装 BepInEx 5 并先运行一次游戏。
[*]解压后把需要的 DLL 复制到 [code]BepInEx/plugins[/code]。
[*]启动游戏后，配置文件会生成在 [code]BepInEx/config[/code]。
[/list]

[size=4][b]兼容性[/b][/size]
如果同时使用 NeutronT 或 NuclearEdition，请参考仓库内兼容性说明。与重叠功能同时使用时，
建议在 NeutronT 配置中设置：
[code]neutron.moveItemShortcuts = 0
neutron.activeInInventory = 0
neutron.showDialogNeeded = 0[/code]

[size=4][b]说明[/b][/size]
作弊与小游戏模块为可选项，请自行决定是否使用；使用作弊模块前建议备份存档。

[size=4][b]鸣谢[/b][/size]
Julian — 套件整理、模块开发与文档。

[size=4][b]授权[/b][/size]
转载请注明作者并附原链接；请勿二次上传或分发修改后的构建。
