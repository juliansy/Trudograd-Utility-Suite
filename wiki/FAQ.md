# 常见问题

## 应该安装哪些模块？

发布包已经包含主插件和所有可选子模块。主插件内的体验优化模块默认启用；附件、成长、作弊、小游戏等子模块可以按需启用或删除对应 DLL。

## 需要另外安装 NeutronT 或 NuclearEdition 吗？

不需要。原 NuclearEdition 的界面与交互功能已经整合进主插件，请不要重复安装外部 NuclearEdition。NeutronT 可以作为独立插件使用，但重叠功能请按 [兼容性](Compatibility.md) 页面关闭。

## 为什么只有一个主 DLL，又有很多子模块 DLL？

主插件处理轻量的界面、物品、经济、装备与角色体验功能；改动较大或偏向玩法调整的功能以独立子模块 DLL 提供，方便按需启用和隔离风险。所有 DLL 都已随发布包提供。

## 设置保存在哪里？

主配置在 `BepInEx\config\TrudogradUtilitySuite.cfg`。子模块会在 `BepInEx\config` 下生成各自配置；`AttachmentPlus` 还有 `BepInEx\config\AttachmentPlus\attachments.ini`。

## 移除模块会怎样？

关闭主插件内模块不会删除存档数据，但删除附件、成长等子模块可能使已有存档中的相关数据失效，建议先备份存档。详见 [安装](Installation.md#移除模块)。
