# Trudograd Utility Suite（特鲁多格勒实用套件）

[English](README.md) | **简体中文**

面向《ATOM RPG: Trudograd》的模块化体验优化与可选增强套件。目标是把原本分散的小插件按功能归类、统一文档与发布流程，并在后续版本中把轻量 QoL 功能合并为一个主插件。

> 当前状态：`0.1.0` 初版（本地已构建并验证，正式版号/推送以发布提交为准）
>
> QoL 分组已合并为单个 `Trudograd.QoL.dll`（内含 9 个功能插件，保留各自原有 GUID 与配置文件名，旧配置可直接沿用）；Attachments、Perks、Cheats、Minigames 作为独立子模块 DLL 打包。

## 模块分类

| 分组 | 目录 | 包含模块 | 说明 |
|---|---|---|---|
| QoL | `modules/QoL/` | QuickItemTransfer、SkillStep、PriceCheck、NoRublePeriod、QuickConsole、ScoutsEye、SkillTweaks、PwaFuel、BeastTongue | 交互与体验优化，计划合入主插件 |
| Attachments | `modules/Attachments/` | AttachmentPlus、AttachmentFit | 配件子模块：自定义配件/配方 + 适配规则放宽 |
| Perks | `modules/Perks/` | CraftingPerks（Perk Growth Tweaks） | 成长数值子模块，改动面大，独立于普通 QoL |
| Cheats | `modules/Cheats/` | ItemDuplicator、StatusTimer | 作弊分组，默认按需安装 |
| Minigames | `modules/Minigames/` | HighStakesBet、BlackjackTweaks、ABSGCheats | 小游戏修改，默认关闭/按需安装 |

## 与外部综合 Mod 的关系

`NeutronT` 与 `NuclearEdition` 不属于本套件的模块目录，作为**外部可选配套插件**处理：

- 它们本身已经是大型综合包，直接塞进本套件会造成“第二个杂糅包”；
- 本套件通过配置开关规避重叠功能（详见 `docs/COMPATIBILITY.md`）；
- 后续计划把其中真正属于通用体验的部分（如对话检定、扫描仪/高亮）逐步提取到本套件的 QoL/Interface 模块，再决定是否继续依赖外部包。

## 文档

- [架构说明](docs/ARCHITECTURE.md)
- [构建说明](docs/BUILDING.md)
- [兼容性说明](docs/COMPATIBILITY.md)
- [路线图](docs/ROADMAP.md)
- [Nexus Mods 发布稿（BBCode）](docs/NEXUS_BBCode.zh-CN.md) / [English](docs/NEXUS_BBCode.md)
- [Wiki](wiki/Home.md)

## 安装（当前阶段）

安装时把发布包中的 `BepInEx/plugins` 内容复制到游戏目录即可。QoL 已合并为一个 DLL；子模块仍为独立 DLL：

```text
BepInEx\plugins\Trudograd.QoL.dll
BepInEx\plugins\<子模块>.dll
BepInEx\config\<模块配置>.cfg
```

详细说明见 [Wiki/Installation](wiki/Installation.md)。

## 已移除的旧版/重复项

- `EagleEye`（已被 `ScoutsEye` 取代）
- `ItemInfoPlus`（已被 `PriceCheck` 取代）
- `QuickMove`（未完成原型，已由 `QuickItemTransfer` 取代）
- `UnlimitedAttachmentSlot.dll.off`（第三方原版 DLL，已归档移除）

## 版本号

- 初版：`0.1.0`（已在本地游戏启动日志中验证所有 QoL 模块从合并 DLL 成功加载）
- Git tag 与 GitHub Release 在推送阶段确定。

## 许可

MIT，见 [LICENSE](LICENSE)。第三方署名与 Neutron/NeutronT 的再分发状态见
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
