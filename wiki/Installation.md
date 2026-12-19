# 安装

## 前置要求

- PC 版《ATOM RPG: Trudograd》
- [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.x x64（Mono 版本）

## 安装步骤

1. 按 BepInEx 官方说明安装到游戏目录，并启动一次游戏，让 BepInEx 创建 `BepInEx\plugins` 和 `BepInEx\config`。
2. 解压 `Trudograd.UtilitySuite.<版本>.zip` 到游戏根目录。压缩包内已包含主插件与全部可选子模块 DLL，会直接放入 `BepInEx\plugins`。
3. 启动游戏。首次运行会在 `BepInEx\config` 生成主配置与各子模块配置。
4. 如果已安装旧的外部插件（例如 `Trudograd.NuclearEdition.dll`），请先移除，避免同一功能被重复补丁。

## 移除模块

- 主程序内的单个模块：在 `BepInEx\config\TrudogradUtilitySuite.cfg` 中把对应模块的 `Enabled` 改为 `false`，或在游戏内配置管理器（若已安装）中关闭。
- 独立子模块：删除 `BepInEx\plugins` 中对应的 DLL；其配置文件会在 `BepInEx\config` 下，可一并删除。
- **注意**：移除附件、成长等会写入存档数据的子模块（如 `AttachmentFit.dll`、`AttachmentPlus.dll`、`CraftingPerks.dll`）可能破坏已有存档，移除前请备份存档。

## 存档安全

- 作弊类模块（`ItemDuplicator`、`StatusTimer`）以及附件/成长类改动会影响存档数据，首次使用前建议备份存档。
- 关闭或删除模块前，请先在存档外确认不会影响已有存档。
