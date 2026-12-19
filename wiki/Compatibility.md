# 兼容性

## 与外部 NuclearEdition 同时使用

本套件已经内置原 NuclearEdition 的界面与交互功能（对话检定显示、锁定高亮、扫描仪亮度/静音/过滤、镜头跟随、汽水机硬币、爆弹牌操作等），并在此基础上做了适配与重新实现。请不要同时安装旧的外部 `Trudograd.NuclearEdition.dll`，否则同一批游戏方法会被重复补丁。

## 与 NeutronT 同时使用

如果同时安装 NeutronT，请在 `BepInEx\config\NeutronT.cfg` 中关闭与本套件重叠的功能：

```ini
neutron.moveItemShortcuts = 0
neutron.activeInInventory = 0
neutron.showDialogNeeded = 0
```

## 重叠功能

不要同时启用会修改同一条交互路径的两个模块，例如：

- `Inventory.QuickItemTransfer` 与 NeutronT 的移动快捷方式；
- `Interface.HighlightEnhancements` 的扫描仪相关功能与 NeutronT 的背包扫描仪选项；
- `Interface.DialogueCheckDisplay` 与 NeutronT 的对话插入；
- 其他快速拾取类模块与 NeutronT 的快速拾取功能。

## 与原版游戏

本套件面向当前游戏版本与 BepInEx 5.4.x（Mono）制作；使用前请先备份存档。
