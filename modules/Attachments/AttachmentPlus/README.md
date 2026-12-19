# Attachment Plus 2.4.2

在运行时用现有配件模板克隆出新配件，不改任何资产文件。存档按名字解析回克隆体，读档后依然有效。

## 配件清单（新增配件改这里）

BepInEx\config\AttachmentPlus\attachments.ini（首次启动自动生成）

每个 [节] 是一个新配件，**节名 = 新配件原型名**（存档/读档用，必须唯一）：

`ini
[rastock_1_plus]
Template = rastock_1
ShortName = 高级枪管支架
Description = 自制的枪管支架，经过加固与微调。\n射击更稳，更容易上手。
Effects = WeaponSkillModifier=-50,AttackAP=-2,Dispersion=-1,ChanceToHit=10,MaxRange=5,ArmorPenetration=10
Fits = Pistol,PP,Rifle,Shotgun,Crossbow,AssaultRifle,MachineGun
MinSkillMount = 40
Cost = 700
`

| 字段 | 说明 |
| --- | --- |
| Template | 作为模板的现有配件原型名（可在 BepInEx\items.csv 查） |
| ShortName / Description | 显示名称 / 说明（\n 换行） |
| Effects | 枚举名=数值，逗号分隔，整表替换模板效果 |
| Fits | 适配武器类型，逗号分隔 |
| MinSkillMount / Cost | 最低铸补技能 / 价值（省略 = 沿用模板） |
| Enabled | alse 可临时禁用该条 |

效果枚举：
ChanceToHit CriticalHitChance MaxRange Dispersion AmmoCapacity ReloadAP JamChance AttackAP BurstCTH AimCTH NonAimCTH NightVision EnemyNightVision LimbAimCTH ArmorPenetration WeaponSkillModifier StunChance

武器类型枚举：
Unarmed Cold Pistol PP Rifle Shotgun Throw Crossbow Grenade AssaultRifle MachineGun

改完清单**重启游戏**生效。某条 Template 不存在会被跳过并写日志。

## 获取

- BepInEx\config\com.julian.attachmentplus.cfg 里的 SpawnKey（默认 **F8**）：把清单里所有配件各放一份进背包；
- 控制台 AddItem <节名>；
- 读档时按名字把 installs / 物品原型修正回克隆体。

## 性能

- 启动后一次性克隆（每个配件一个 ScriptableObject 副本），之后 Update 直接返回；
- 补丁只在读档、控制台、开配件界面、按 F8 时跑，没有逐帧逻辑；
- 没有新增纹理/模型，图标与模型复用模板。

## 已知限制

- 还没有铸补配方（需要另行克隆 CraftProto）；
- 新配件与原版共享图标与模型。

## 卸载 / 改名的注意事项

存档只记录原型名；如果插件不在或名字找不到：
- 背包里的配件会退回游戏自带的 Fallback 占位物品（日志会有 Fallback Proto 报错）；
- 已装在枪上的配件会变成 null 引用，读取武器属性时可能抛异常。

因此：**卸载前先把该配件从所有枪上卸下并备份存档**；改名时保留旧名或写进 `Aliases`。






## StatModifiers（角色属性词条）

配件还可以带角色属性词条，写进 `StatModifiers`，例如 `StatModifiers = Sequence=1`（行动顺序 +1）。这些会通过 `Weapon.CollectAttachmentModifiers` 加进角色属性；不写则沿用模板的通用修饰符列表。含义说明见 `attachments.ini` 顶部注释。


## Requirements（武器需求修正，2.2.1）

清单新增 `Requirements` 字段，格式 `枚举名=数值`，例如 `Requirements = Strength=-1`（武器技能要求力量 -1，对应游戏里的 `weaponmod.attr_modifier` 行）。它写入 `WeaponModProto.Requirements`（`WeaponProto/Requirement{ModifyType _type; int _value}[]`），武器实际需求由 `Weapon.get_Requirements` 合并原型需求和已装配件需求。省略则沿用模板的 Requirements。



## 存档安全（2.4.0）

- `attachments.snapshot`（config/AttachmentPlus/下）记录各节 name|template|modtype|fits|shortname；
- 启动时告警：节名与原版配件同名、Template 不存在、Template 变更；
- 旧节名消失时会尝试自动映射到同 Template/ModType 的新节（修复旧存档）；
- 改节名必须写 `Aliases`；换 Template 建议新起节名。


## 2.4.1 修复

读档时 `Item/Weapon/WeaponMod.DeserializeProto` 改为 Prefix：自定义配件直接设置 `mProto` 并跳过原 `Entity.LoadProto`，避免原版原型找不到时走 `Fallback` → `Instantiate(null)` 抛异常（原因：背包里留有自定义配件物品的存档读档黑屏）。


## 2.4.2 修复

- `Weapon.Deserialize` 原版在填完 `installs` 后会立即调用 `CreateWeaponModes`，此时自定义配件槽位是 `null`，`CreateWeaponModes` 读 `WeaponModProto.specialAttack` 抛 NullReferenceException。
- 新增 `Weapon.CreateWeaponModes` prefix：在 `CurrentWeaponNode` 有效期间，用存档 JSON 里的 `installs` 名字把 null 槽位替换成克隆体。

