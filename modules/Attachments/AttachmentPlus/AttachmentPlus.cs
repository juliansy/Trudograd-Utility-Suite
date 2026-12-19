using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AttachmentPlus
{
    [BepInPlugin(Guid, "Attachment Plus", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.julian.attachmentplus";
        public const string Version = "2.8.4";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Verbose;
        internal static ConfigEntry<KeyCode> SpawnKey;
        internal static ConfigEntry<int> SpawnCount;
        internal static ConfigEntry<bool> DumpCrafts;
        internal static ConfigEntry<bool> DumpWeapons;

        internal sealed class Def
        {
            public string Name, Template, ShortName, Description;
            public List<string> Aliases = new List<string>();
            public WeaponModProto.WeaponModifier[] Mods = new WeaponModProto.WeaponModifier[0];
            public List<Modifier> StatMods;   // null = 沿用模板的 ItemProto.Modifiers
            public WeaponProto.Requirement[] Reqs;   // null = 沿用模板的 Requirements
            public bool ReqSet;
            public int FitMask;
            public int MinSkillMount = -1;
            public int Cost = -1;
            public bool Enabled = true;
            // SpecialAttack 覆盖（模板配件自带 specialAttack 时可用）
            public bool SaDirty;
            public int? SaDamageMin, SaDamageMax, SaDamageRadius;
            public WeaponTypeEx? SaWeaponTypeEx;
            public AttackMode? SaAttackMode;
            public FatalityType? SaFatalityType;
            public WeaponProto.DamageTypeParam? SaDamageType;
            public WeaponPerk? SaPerks;
            public WeaponPerkEx? SaPerksEx;
            public int? SaSingleAP, SaSingleRange, SaSingleShots, SaSingleDispersion;
        }

        internal static readonly List<Def> Defs = new List<Def>();

        // 上次成功创建时各节的身份信息：名字|模板|ModType|Fits|ShortName
        internal static string SnapshotPath;
        private static readonly Dictionary<string, string[]> _snapshot = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        internal static JSon.JNode CurrentWeaponNode;   // Weapon.Deserialize 期间临时保存 JSON，供 CreateWeaponModes 之前修正 installs

        internal static readonly Dictionary<string, WeaponModProto> Clones =
            new Dictionary<string, WeaponModProto>(StringComparer.OrdinalIgnoreCase);

        // 旧名字/别名 → 同一个克隆体（改名后旧存档仍可解析）
        internal static readonly Dictionary<string, WeaponModProto> Aliases =
            new Dictionary<string, WeaponModProto>(StringComparer.OrdinalIgnoreCase);

        internal static string ManifestPath;
        internal static bool Created;
        private float _nextTry;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);
            Verbose = Config.Bind("Debug", "Verbose", false, "输出调试日志。");
            SpawnKey = Config.Bind("Debug", "SpawnKey", KeyCode.F8, "按此键把全部新配件放进背包（None 关闭）。");
            DumpCrafts = Config.Bind("Debug", "DumpCrafts", false, "打开铸补界面时把全部 CraftProto 导出到 BepInEx\\config\\crafts.csv。");
            DumpWeapons = Config.Bind("Debug", "DumpWeapons", false, "打开铸补界面时把全部 WeaponProto / WeaponModProto 导出到 BepInEx\\config\\weapons.csv。");
            SpawnCount = Config.Bind("Debug", "SpawnCount", 1,
                new ConfigDescription("每次按 SpawnKey 给每个配件放入的份数。", new AcceptableValueRange<int>(1, 999)));

            ManifestPath = Path.Combine(Paths.ConfigPath, "AttachmentPlus", "attachments.ini");
            SnapshotPath = Path.Combine(Path.GetDirectoryName(ManifestPath), "attachments.snapshot");
            EnsureManifest();
            ParseManifest();
            LoadSnapshot();
            CraftBuilder.Init(ManifestPath);

            try
            {
                new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
                Log.LogInfo("Attachment Plus " + Version + " loaded, " + Defs.Count + " 个配件定义");
            }
            catch (Exception e)
            {
                Log.LogError("patch failed: " + e);
            }
        }

        private void Update()
        {
            if (!Created)
            {
                if (Time.unscaledTime < _nextTry) return;
                _nextTry = Time.unscaledTime + 1f;
                TryCreate();
                return;
            }

            if (SpawnKey.Value != KeyCode.None && Input.GetKeyDown(SpawnKey.Value))
                SpawnAll();
        }

        // ---------- 清单文件 ----------

        private const string DefaultManifest = @"# Attachment Plus 配件清单
#
# 每个 [节] 是一个新配件，节名 = 新配件的原型名（存档/读档用，务必唯一）。
# 字段：
#   Template       = 作为模板的现有配件原型名
#   ShortName      = 显示名称
#   Description    = 说明文本（\n 表示换行）
#   Effects        = 武器属性词条，格式 枚举名=数值，逗号分隔；整表替换模板效果
#   StatModifiers  = 角色属性词条，格式 枚举名=数值，逗号分隔（会加到装备者的角色属性上；
#                    省略 = 沿用模板）
#   Fits           = 适配武器类型，逗号分隔
#   MinSkillMount  = 最低铸补技能（省略 = 沿用模板）
#   Requirements   = 角色属性需求修正，格式 枚举名=数值，逗号分隔（叠加在武器本身的需求上，
#                    例如 Strength=-1 表示「武器技能要求力量 -1」）；省略 = 沿用模板
#   Cost           = 价值（省略 = 沿用模板）
#   Enabled        = true/false（省略 = true）
#   Aliases        = 旧原型名，逗号分隔；改过名时把旧名字填这里，旧存档仍能读回本配件
#
# ==== 存档安全（重要）====
#   - 节名、Template、ModType、Fits 是“身份字段”：存档按 节名 记录已装配件，改这些字段可能让旧存档里
#     该配件槽位错位/失效，甚至读档卡死。
#   - 只要改节名，就把旧名字写进 Aliases；只要换 Template，强烈建议另起新节名并把旧名写进 Aliases。
#   - 只改 Effects/StatModifiers/Requirements/Cost/ShortName/Description 一般不会破坏存档（数值即时生效）。
#   - 新节名不要与游戏原版原型同名（mod 会在启动时告警），否则会影响所有原版同名配件。
#   - 插件会在 config 目录写 attachments.snapshot 记录各节身份，并在改名时尝试自动建立旧名映射。
#
# ==== Effects：武器属性（WeaponModifierType）====
#   ChanceToHit         = 命中几率
#   CriticalHitChance   = 暴击几率
#   MaxRange            = 最大射程
#   Dispersion          = 射击散布（正数变差，负数更准）
#   AmmoCapacity        = 弹匣容量
#   ReloadAP            = 装弹消耗行动点（正数更差）
#   JamChance           = 卡壳几率
#   AttackAP            = 攻击消耗行动点（正数更差）
#   BurstCTH            = 爆发命中几率
#   AimCTH              = 瞄准命中几率
#   NonAimCTH           = 非瞄准命中几率
#   NightVision         = 夜视
#   EnemyNightVision    = 敌方夜视：玩家角色在 N 格以内时，移除敌人在夜间朝玩家角色射击的惩罚
#   LimbAimCTH          = 瞄准肢体命中几率
#   ArmorPenetration    = 无视护甲几率
#   WeaponSkillModifier = 武器技能要求（负数降低要求）
#   StunChance          = 击晕几率
#
# ==== StatModifiers：角色属性（Modifier.ModifyType）====
#   Strength / Perception / Endurance / Charisma / Intelligence / Agility / Luck
#                       力量 / 注意力(感知) / 耐力 / 品格(魅力) / 智力 / 敏捷 / 幸运
#   SmallGuns / BigGuns / AutomaticFirearms / Unarmed / MeleeWeapons / Throwing
#                       手枪和冲锋枪 / 步枪和霰弹枪 / 自动枪械 / 武术 / 近战武器 / 投掷武器
#   FirstAid / Crafting / Sneak / Lockpick / Steal / Alertness / Science
#                       急救 / 铸补 / 潜行 / 撬锁 / 扒窃 / 警觉 / 科学
#   Speech / Barter / Gambling / Outdoorsman
#                       口才 / 讨价还价 / 赌博 / 生存
#   ActionPoints / ArmorClass / CarryWeight / CriticalChance
#                       行动点 / 闪避 / 负重 / 暴击率
#   DamageResistance / DamageThreshold / HitPoints / HealingRate
#                       伤害抵抗 / 伤害阈值 / 生命值 / 回复
#   MeleeDamage / RangeDamage / Sequence / SkillRate / Level
#                       近战伤害 / 最大范围伤害 / 行动顺序 / 每级技能点 / 等级
#   FireResistance / ToxicResistance / ColdResistance
#                       火焰抗性 / 毒素抗性 / 寒冷抗性
#   DamageResistanceHead / DamageThresholdHead / DamageResistanceShield / DamageThresholdShield
#                       伤害抵抗(头部) / 伤害阈值(头部) / 伤害抵抗(护盾) / 伤害阈值(护盾)
#   HP_Per_Lever          每级生命值
#   DialogUnderworldCharisma / DialogUnderworldStrength  对话(阴暗面)品格 / 力量
#   None / Unused / Unused2 / NoName / MAX  无效果/保留项
#
# 注意：Requirements 里的枚举名同样用上面的 ModifyType 名（常见：Strength/Endurance/Agility/
#       Intelligence/Perception/Charisma/Luck，以及 SmallGuns/BigGuns/AutomaticFirearms 等技能）。
#
# ==== Fits：适配武器类型（WeaponTypeEx）====
#   Unarmed Cold Pistol PP Rifle Shotgun Throw Crossbow Grenade AssaultRifle MachineGun
#   武术 / 冷兵器 / 手枪 / 冲锋枪 / 步枪 / 霰弹枪 / 投掷 / 弩 / 手雷 / 突击步枪 / 机枪
#
# ==== 槽位规则（2.8.x）====
#   非近战武器固定补齐 Muzzle / Underbarrel / Magazine / Scope / Stock 五个槽；
#   Barrel(枪管) 与 Grip(握把) 仅在武器原型原生 Attachments 位掩码里有时显示。
#   （全游戏原版没有 Barrel 类型的配件，也没有带 Barrel 位的武器。）
#   近战(Cold) 与拳(Unarmed) 武器固定只显示 Muzzle(补偿器) + Grip(握把) 两个槽；
#   其中带弹药的原型（如 Glove_Gun，有 Ammo 路径）额外显示 Magazine(弹匣) 槽。
#
# ==== SpecialAttack：特殊攻击模式覆盖（2.7.0+）====
#   仅当 Template 配件自带 specialAttack 时有效（如 bayonet_2 的「刺刀突击」）。
#   插件会先复制一份 specialAttack 再改，不影响原版与其他武器。
#   字段（=后为数值或枚举名）：
#   SpecialAttack.DamageMin / SpecialAttack.DamageMax      伤害下限 / 上限
#   SpecialAttack.DamageRadius                             溅射半径
#   SpecialAttack.WeaponTypeEx                             技能类型：Cold=近战武器，Unarmed=武术 等
#   SpecialAttack.AttackMode                              攻击模式/动作：Base=普通, Butt=枪托砸, Thrust=刺击, FalconStrike=隼击, Grenade=榴弹发射（近战/下挂榴弹都用）
#   SpecialAttack.FatalityType                            处决动画变体：None / Variant1 / Variant2 / Variant3（主要影响近战处决表现，非近战一般为 -1）
#   SpecialAttack.DamageType                              伤害类型：Normal=普通, Explosion=爆炸, Laser=激光, Fire=火焰, Electrical=电击, Gauge=霰弹, Slime=腐蚀
#                                                         （影响抗性/伤害结算，如榴弹=Explosion，火焰类会走 FireResistance）
#   SpecialAttack.Perks                                    武器能力位，逗号分隔，如 Skinning,Pierce20,Stun20
#   SpecialAttack.PerksEx                                  扩展能力位，逗号分隔，如 PushBack20,Pierce15
#   SpecialAttack.Single.AP / Single.Range / Single.Shots / Single.Dispersion
#                                                          普通模式的行动点 / 射程 / 发数 / 散布
#   或（推荐，类似 Effects 的单行写法，逗号分隔字段，多值能力用 | 分隔）：
#   SpecialAttack = DamageMin=4,DamageMax=20,Perks=Skinning|Pierce20,PerksEx=PushBack20,WeaponTypeEx=Cold,Single.AP=2
#   示例（对应 bayonet_2 的刺刀突击：剥皮、20% 破甲、20% 击退、伤害4-20、AP2）：
#   # SpecialAttack = DamageMin=4,DamageMax=20,Perks=Skinning|Pierce20,PerksEx=PushBack20,WeaponTypeEx=Cold,Single.AP=2
#   （单个字段写法仍兼容，例如 SpecialAttack.DamageMin = 4）
#
# 改完清单重启游戏；Template 必须存在，否则该条会被跳过并在日志里告警。

[rastock_1_plus]
Template = rastock_1
ShortName = 高级枪管支架
Description = 自制的枪管支架，经过加固与微调。\n射击更稳，更容易上手。
Effects = WeaponSkillModifier=-50,AttackAP=-2,Dispersion=-1,ChanceToHit=10,MaxRange=5,ArmorPenetration=10
Fits = Pistol,PP,Rifle,Shotgun,Crossbow,AssaultRifle,MachineGun
MinSkillMount = 40
Cost = 700
";

        private static void EnsureManifest()
        {
            try
            {
                if (File.Exists(ManifestPath)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(ManifestPath));
                File.WriteAllText(ManifestPath, DefaultManifest, new System.Text.UTF8Encoding(false));
                Log.LogInfo("已生成默认配件清单: " + ManifestPath);
            }
            catch (Exception e)
            {
                Log.LogWarning("写入清单失败: " + e.Message);
            }
        }

        private static void ParseManifest()
        {
            Defs.Clear();
            try
            {
                if (!File.Exists(ManifestPath)) return;

                Def cur = null;
                foreach (var raw in File.ReadAllLines(ManifestPath))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;

                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        cur = new Def { Name = line.Substring(1, line.Length - 2).Trim() };
                        Defs.Add(cur);
                        continue;
                    }
                    if (cur == null) continue;

                    var eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var key = line.Substring(0, eq).Trim();
                    var val = line.Substring(eq + 1).Trim();

                    if (key.Equals("specialattack", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var part in (val ?? "").Split(','))
                        {
                            var kv = part.Split(new[] { '=' }, 2);
                            if (kv.Length != 2) continue;
                            var fld = kv[0].Trim();
                            var fval = kv[1].Trim().Replace('|', ',');
                            if (fld.Length > 0) ParseSpecialAttack(cur, fld, fval);
                        }
                        continue;
                    }
                    if (key.StartsWith("specialattack.", StringComparison.OrdinalIgnoreCase))
                    {
                        ParseSpecialAttack(cur, key.Substring("specialattack.".Length).Trim(), val);
                        continue;
                    }

                    switch (key.ToLowerInvariant())
                    {
                        case "template": cur.Template = val; break;
                        case "shortname": cur.ShortName = val; break;
                        case "description": cur.Description = val.Replace("\\n", "\n"); break;
                        case "effects": cur.Mods = ParseEffects(val); break;
                        case "fits": cur.FitMask = ParseFits(val); break;
                        case "statmodifiers": cur.StatMods = ParseStatMods(val); break;
                        case "requirements": cur.Reqs = ParseReqs(val); cur.ReqSet = true; break;
                        case "minskillmount":
                            if (int.TryParse(val, out var ms)) cur.MinSkillMount = ms;
                            break;
                        case "cost":
                            if (int.TryParse(val, out var c)) cur.Cost = c;
                            break;
                        case "enabled":
                            cur.Enabled = !val.Equals("false", StringComparison.OrdinalIgnoreCase);
                            break;
                        case "aliases":
                            foreach (var a in (val ?? "").Split(','))
                            {
                                var an = a.Trim();
                                if (an.Length > 0) cur.Aliases.Add(an);
                            }
                            break;
                    }
                }
            }
            catch (Exception e)
            {
                Log.LogWarning("解析清单失败: " + e.Message);
            }
        }

        private static void ParseSpecialAttack(Def cur, string field, string val)
        {
            cur.SaDirty = true;
            var f = field.ToLowerInvariant();
            try
            {
                switch (f)
                {
                    case "damagemin": cur.SaDamageMin = int.Parse(val); break;
                    case "damagemax": cur.SaDamageMax = int.Parse(val); break;
                    case "damageradius": cur.SaDamageRadius = int.Parse(val); break;
                    case "weapontypeex": cur.SaWeaponTypeEx = (WeaponTypeEx)Enum.Parse(typeof(WeaponTypeEx), val, true); break;
                    case "attackmode": cur.SaAttackMode = (AttackMode)Enum.Parse(typeof(AttackMode), val, true); break;
                    case "fatalitytype": cur.SaFatalityType = (FatalityType)Enum.Parse(typeof(FatalityType), val, true); break;
                    case "damagetype": cur.SaDamageType = (WeaponProto.DamageTypeParam)Enum.Parse(typeof(WeaponProto.DamageTypeParam), val, true); break;
                    case "perks": cur.SaPerks = (WeaponPerk)Enum.Parse(typeof(WeaponPerk), val.Replace('|', ','), true); break;
                    case "perksex": cur.SaPerksEx = (WeaponPerkEx)Enum.Parse(typeof(WeaponPerkEx), val.Replace('|', ','), true); break;
                    case "single.ap":
                    case "singleap": cur.SaSingleAP = int.Parse(val); break;
                    case "single.range":
                    case "singlerange": cur.SaSingleRange = int.Parse(val); break;
                    case "single.shots":
                    case "singleshots": cur.SaSingleShots = int.Parse(val); break;
                    case "single.dispersion":
                    case "singledispersion": cur.SaSingleDispersion = int.Parse(val); break;
                    default: Log.LogWarning("未知的 SpecialAttack 字段: " + field); break;
                }
            }
            catch (Exception e) { Log.LogWarning("无效的 SpecialAttack 字段 " + field + "=" + val + ": " + e.Message); }
        }

        private static WeaponModProto.WeaponModifier[] ParseEffects(string text)
        {
            var list = new List<WeaponModProto.WeaponModifier>();
            foreach (var part in (text ?? "").Split(','))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) continue;
                var name = kv[0].Trim();
                if (name.Length == 0) continue;
                if (!int.TryParse(kv[1].Trim(), out var val)) { Log.LogWarning("无效的效果数值: " + part); continue; }
                if (!Enum.TryParse(typeof(WeaponModProto.WeaponModifierType), name, true, out var et))
                { Log.LogWarning("未知的效果类型: " + name); continue; }
                var m = default(WeaponModProto.WeaponModifier);
                m.type = (WeaponModProto.WeaponModifierType)et;
                m.value = val;
                list.Add(m);
            }
            return list.ToArray();
        }

        private static WeaponProto.Requirement[] ParseReqs(string text)
        {
            var list = new List<WeaponProto.Requirement>();
            foreach (var part in (text ?? "").Split(','))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) continue;
                var name = kv[0].Trim();
                if (name.Length == 0) continue;
                if (!int.TryParse(kv[1].Trim(), out var val)) { Log.LogWarning("无效的要求数值: " + part); continue; }
                if (!Enum.TryParse(typeof(Modifier.ModifyType), name, true, out var mt))
                { Log.LogWarning("未知的要求属性: " + name); continue; }
                list.Add(new WeaponProto.Requirement { _type = (Modifier.ModifyType)mt, _value = val });
            }
            return list.ToArray();
        }

        private static List<Modifier> ParseStatMods(string text)
        {
            var list = new List<Modifier>();
            foreach (var part in (text ?? "").Split(','))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) continue;
                var name = kv[0].Trim();
                if (name.Length == 0) continue;
                if (!int.TryParse(kv[1].Trim(), out var val)) { Log.LogWarning("无效的角色属性数值: " + part); continue; }
                if (!Enum.TryParse(typeof(Modifier.ModifyType), name, true, out var mt))
                { Log.LogWarning("未知的角色属性: " + name); continue; }
                list.Add(new Modifier((Modifier.ModifyType)mt, val));
            }
            return list;
        }

        private static int ParseFits(string text)
        {
            int mask = 0;
            foreach (var n in (text ?? "").Split(','))
            {
                var s = n.Trim();
                if (s.Length == 0) continue;
                if (Enum.TryParse(typeof(WeaponTypeEx), s, true, out var v))
                    mask |= 1 << ((int)v & 31);
                else
                    Log.LogWarning("未知的武器类型: " + s);
            }
            return mask;
        }

        // ---------- 克隆 ----------

        internal static void TryCreate()
        {
            foreach (var def in Defs)
            {
                if (!def.Enabled || string.IsNullOrEmpty(def.Name) || string.IsNullOrEmpty(def.Template)) continue;
                if (Clones.ContainsKey(def.Name)) continue;

                try
                {
                    var template = ResourceManager.Load<WeaponModProto>("Entities/WeaponMod/" + def.Template, ".asset");
                    if (template == null)
                    {
                        Log.LogWarning("[配件][警告] " + def.Name + " 的 Template=" + def.Template + " 不存在，已跳过；若有旧存档引用该配件会读回空配件！");
                        continue;
                    }

                    var vanilla = ResourceManager.Load<WeaponModProto>("Entities/WeaponMod/" + def.Name, ".asset");
                    if (vanilla != null)
                        Log.LogWarning("[配件][警告] 节名 " + def.Name + " 与游戏原版配件原型同名，将覆盖原版行为（会影响所有同名配件与旧存档），建议改用新名字。");

                    var clone = UnityEngine.Object.Instantiate(template);
                    clone.name = def.Name;

                    AccessTools.Field(typeof(EntityProto), "m_Localization")?.SetValue(clone, "item." + def.Name.ToLowerInvariant());
                    clone.WeaponModifiers = def.Mods;
                    if (def.FitMask != 0)
                    {
                        var fitField = AccessTools.Field(typeof(WeaponModProto), "WeaponFits");
                        if (fitField != null) fitField.SetValue(clone, Enum.ToObject(fitField.FieldType, def.FitMask));
                    }
                    if (def.MinSkillMount >= 0) clone.MinSkillMount = def.MinSkillMount;
                    if (def.Cost >= 0) clone.Cost = def.Cost;
                    if (def.StatMods != null) clone.Modifiers = def.StatMods;
                    if (def.ReqSet) clone.Requirements = def.Reqs;

                    if (def.SaDirty && clone.specialAttack != null)
                    {
                        var sa = UnityEngine.Object.Instantiate(clone.specialAttack);
                        sa.name = clone.specialAttack.name;
                        if (def.SaDamageMin.HasValue) sa.DamageMin = def.SaDamageMin.Value;
                        if (def.SaDamageMax.HasValue) sa.DamageMax = def.SaDamageMax.Value;
                        if (def.SaDamageRadius.HasValue) sa.DamageRadius = def.SaDamageRadius.Value;
                        if (def.SaWeaponTypeEx.HasValue) sa.weaponTypeEx = def.SaWeaponTypeEx.Value;
                        if (def.SaAttackMode.HasValue) sa.attackMode = def.SaAttackMode.Value;
                        if (def.SaFatalityType.HasValue) sa.fatalityType = def.SaFatalityType.Value;
                        if (def.SaDamageType.HasValue) sa.DamageType = def.SaDamageType.Value;
                        if (def.SaPerks.HasValue) sa.Perks = def.SaPerks.Value;
                        if (def.SaPerksEx.HasValue) sa.PerksEx = def.SaPerksEx.Value;
                        var sm = sa.Single;
                        if (def.SaSingleAP.HasValue) sm.AP = def.SaSingleAP.Value;
                        if (def.SaSingleRange.HasValue) sm.Range = def.SaSingleRange.Value;
                        if (def.SaSingleShots.HasValue) sm.Shots = def.SaSingleShots.Value;
                        if (def.SaSingleDispersion.HasValue) sm.Dispersion = def.SaSingleDispersion.Value;
                        sa.Single = sm;
                        clone.specialAttack = sa;
                    }

                    if (_snapshot.TryGetValue(def.Name, out var old) && old.Length >= 5)
                    {
                        if (!string.Equals(old[1], def.Template, StringComparison.OrdinalIgnoreCase))
                            Log.LogWarning("[配件][警告] " + def.Name + " 的 Template 已由 " + old[1] + " 变为 " + def.Template +
                                           "：已装该配件的旧存档可能槽位错位/失效；建议新起节名并把旧名写进 Aliases");
                    }

                    Clones[def.Name] = clone;
                    foreach (var a in def.Aliases) Aliases[a] = clone;
                    InjectText(clone, def);
                    if (Plugin.Verbose.Value)
                        Log.LogInfo("[配件] 已创建 " + clone.name + "（模板 " + def.Template + "）" +
                                    " MinSkillMount=" + clone.MinSkillMount + " (def=" + def.MinSkillMount + ")" +
                                    " Cost=" + clone.Cost + " (def=" + def.Cost + ")" +
                                    " Effects=" + def.Mods.Length + " StatMods=" + (def.StatMods == null ? "keep" : def.StatMods.Count.ToString()) + " Reqs=" + (def.ReqSet ? def.Reqs.Length.ToString() : "keep") + " Fits=0x" + def.FitMask.ToString("X"));
                }
                catch (Exception e)
                {
                    if (Verbose.Value) Log.LogWarning("创建 " + def.Name + " 失败: " + e.Message);
                }
            }

            AutoAliasFromSnapshot();
            SaveSnapshot();

            if (Defs.All(d => !d.Enabled || Clones.ContainsKey(d.Name)))
            {
                Created = true;
                Log.LogInfo("[配件] 全部克隆完成，共 " + Clones.Count + " 个");
                CraftBuilder.EnsureCustomCrafts();
            }
        }

        internal static void DumpWeaponData()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("kind,name,caption,type,attachmentsMask,attachments,indexList,isMelee,specialAttack,fitList,modType,minSkillMount,weaponFits,requirements,modifiers");
                var weapons = ResourceManager.LoadAll<WeaponProto>("Entities/Weapon", ".asset") ?? new WeaponProto[0];
                foreach (var w in weapons)
                {
                    if (w == null) continue;
                    var names = new List<string>();
                    foreach (WeaponProto.AttachmentType at in Enum.GetValues(typeof(WeaponProto.AttachmentType)))
                        if ((w.Attachments & at) == at) names.Add(at.ToString());
                    var idx = new List<string>();
                    for (int i = 0; i < 10; i++)
                    {
                        int v = w.IndexOfAttachment(i);
                        if (v < 0) break;
                        idx.Add(((WeaponProto.AttachmentType)v).ToString());
                    }
                    sb.AppendLine(string.Join(",", Csv("weapon"), Csv(w.name), Csv(w.Caption), Csv(w.weaponTypeEx.ToString()),
                        ((int)w.Attachments).ToString(), Csv(string.Join("|", names)), Csv(string.Join("|", idx)), w.IsMeleeWeapon().ToString(),
                        "", "", "", "", "", ""));
                }
                var mods = ResourceManager.LoadAll<WeaponModProto>("Entities/WeaponMod", ".asset") ?? new WeaponModProto[0];
                foreach (var md in mods)
                {
                    if (md == null) continue;
                    var fits = new List<string>();
                    if (md.FitList != null) foreach (var f in md.FitList) if (f != null) fits.Add(f.name);
                    var reqs = new List<string>();
                    if (md.Requirements != null) foreach (var r in md.Requirements) reqs.Add(r._type + "=" + r._value);
                    var modsList = new List<string>();
                    if (md.WeaponModifiers != null) foreach (var mm in md.WeaponModifiers) modsList.Add(mm.type + "=" + mm.value);
                    sb.AppendLine(string.Join(",", Csv("weaponmod"), Csv(md.name), Csv(md.Caption), "",
                        "", "", "", "", Csv(md.specialAttack != null ? md.specialAttack.name : ""), Csv(string.Join("|", fits)),
                        md.ModType.ToString(), md.MinSkillMount.ToString(), ((int)md.WeaponFits).ToString(),
                        Csv(string.Join("|", reqs)), Csv(string.Join("|", modsList))));
                }
                string path = Path.Combine(Path.GetDirectoryName(Plugin.ManifestPath) ?? ".", "..", "weapons.csv");
                File.WriteAllText(path, sb.ToString(), new System.Text.UTF8Encoding(false));
                Plugin.Log.LogInfo("[武器导出] " + path + " (" + weapons.Length + " 武器 / " + mods.Length + " 配件)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[武器导出] 失败: " + e); }
        }

        private static string Csv(string v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";

        private static void InjectText(WeaponModProto clone, Def def)
        {
            try
            {
                var dict = AccessTools.Field(typeof(Localization), "m_DataBase")?.GetValue(null) as Dictionary<string, string>;
                if (dict == null) return;
                dict["craft.group.5"] = "配件";
                var key = "item." + def.Name.ToLowerInvariant();
                dict[key + ".short"] = string.IsNullOrEmpty(def.ShortName) ? def.Name : def.ShortName;
                if (!string.IsNullOrEmpty(def.Description)) dict[key + ".full"] = def.Description;
            }
            catch (Exception e)
            {
                if (Verbose.Value) Log.LogWarning("本地化注入失败: " + e.Message);
            }
        }

        internal static void ReInjectAll()
        {
            foreach (var kv in Clones)
            {
                var def = Defs.FirstOrDefault(d => string.Equals(d.Name, kv.Key, StringComparison.OrdinalIgnoreCase));
                if (def != null) InjectText(kv.Value, def);
            }
        }

        // ---------- 存档安全：快照 / 自动别名 ----------

        private static void LoadSnapshot()
        {
            try
            {
                _snapshot.Clear();
                if (!File.Exists(SnapshotPath)) return;
                foreach (var raw in File.ReadAllLines(SnapshotPath))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    var parts = line.Split('|');
                    if (parts.Length >= 2) _snapshot[parts[0].Trim()] = parts;
                }
            }
            catch (Exception e) { Log.LogWarning("读取快照失败: " + e.Message); }
        }

        private static void SaveSnapshot()
        {
            try
            {
                var lines = new List<string>
                {
                    "# 勿手改：记录各节首次/最近成功创建时的身份，用于检测改名和兼容旧存档",
                    "# name|template|modtype|fits|shortname"
                };
                foreach (var kv in _snapshot) lines.Add(string.Join("|", kv.Value));

                foreach (var def in Defs)
                {
                    if (!Clones.TryGetValue(def.Name, out var clone)) continue;
                    var line = string.Join("|", def.Name, def.Template, clone.ModType.ToString(),
                        def.FitMask.ToString("X"), def.ShortName ?? "");
                    if (!_snapshot.ContainsKey(def.Name)) lines.Add(line);
                }

                File.WriteAllText(SnapshotPath, string.Join("\n", lines) + "\n", new System.Text.UTF8Encoding(false));
            }
            catch (Exception e) { if (Verbose.Value) Log.LogWarning("写快照失败: " + e.Message); }
        }

        private static void AutoAliasFromSnapshot()
        {
            foreach (var kv in _snapshot)
            {
                var oldName = kv.Key;
                var old = kv.Value;
                if (old.Length < 2) continue;
                if (Clones.ContainsKey(oldName) || Aliases.ContainsKey(oldName)) continue;

                var oldTemplate = old[1];
                var oldModType = old.Length >= 3 ? old[2] : "";
                var oldShort = old.Length >= 5 ? old[4] : "";

                var candidates = Defs.Where(d =>
                        string.Equals(d.Template, oldTemplate, StringComparison.OrdinalIgnoreCase) &&
                        Clones.ContainsKey(d.Name) &&
                        (oldModType.Length == 0 || Clones[d.Name].ModType.ToString() == oldModType))
                    .ToList();

                if (candidates.Count == 0) continue;

                var pick = candidates.FirstOrDefault(d => string.Equals(d.ShortName ?? "", oldShort, StringComparison.Ordinal));
                if (pick == null && candidates.Count == 1) pick = candidates[0];
                if (pick == null)
                {
                    Log.LogWarning("[配件][警告] 旧配件 " + oldName + " 已不在清单中且无法唯一匹配到新节，旧存档可能读回空配件；请临时把旧节加回或在 Aliases 中指向新名字");
                    continue;
                }

                Aliases[oldName] = Clones[pick.Name];
                Log.LogWarning("[配件][修复] 旧配件名 " + oldName + " 已不在清单中，已自动映射到 " + pick.Name + "（旧存档可用）");
            }
        }

        // ---------- 按名查找 ----------

        internal static WeaponModProto FindClone(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var idx = name.LastIndexOf('/');
            if (idx >= 0) name = name.Substring(idx + 1);
            if (Clones.TryGetValue(name, out var c)) return c;
            return Aliases.TryGetValue(name, out c) ? c : null;
        }

        internal static Item GetItemForConsole(string path)
        {
            var clone = FindClone(path);
            return clone == null ? null : clone.CreateEntity() as Item;
        }

        // ---------- F8：把全部配件放进背包 ----------

        // 注意：不要放在 OnGUI 里 —— OnGUI 每帧会被调用多次（Layout/Repaint/事件），
        // GetKeyDown 会重复命中，导致一次按键放入多份。改在 Update 里处理。
        private void SpawnAll()
        {
            if (Clones.Count == 0) return;

            try
            {
                var inv = Game.World?.Player?.CharacterComponent?.Character?.Inventory;
                if (inv == null) return;

                int n = 0;
                foreach (var clone in Clones.Values)
                {
                    for (int k = 0; k < SpawnCount.Value; k++)
                    {
                        var item = clone.CreateEntity() as Item;
                        if (item == null) break;
                        item.Count = 1;
                        inv.Add(item, false);
                        n++;
                    }
                }
                Game.World?.HUD?.Inventory?.InvalidateBackpack();
                Log.LogInfo("[配件] 已放入背包 " + n + " 个配件（" + Clones.Count + " 种 × " + SpawnCount.Value + "）");
            }
            catch (Exception e)
            {
                Log.LogWarning("[配件] 放入背包失败：" + e.Message);
            }
        }
    }

    // ---------- 本地化加载完成 ----------

    [HarmonyPatch(typeof(Localization), "Setup")]
    internal static class PatchLocalizationSetup
    {
        private static void Postfix() { if (Plugin.Clones.Count > 0) Plugin.ReInjectAll(); }
    }

    [HarmonyPatch(typeof(Localization), "LoadStrings")]
    internal static class PatchLocalizationLoad
    {
        private static void Postfix() { if (Plugin.Clones.Count > 0) Plugin.ReInjectAll(); }
    }

    // ---------- 读档修正原型 ----------
    // 注意：这里必须用 Prefix 并跳过原方法。原方法 Entity.LoadProto 在找不到原型时
    // 会走 Fallback：Resources.Load<EntityProto>("Fallback") 为 null → Instantiate(null) 抛异常，
    // 导致含自定义配件（作为背包物品）的存档读档崩溃。

    [HarmonyPatch(typeof(Item), "DeserializeProto")]
    internal static class PatchItemDeserializeProto
    {
        private static bool Prefix(Item __instance, JSon.JNode node)
        {
            try
            {
                var clone = Plugin.FindClone(node?["proto"]?.Value);
                if (clone == null) return true;
                AccessTools.Field(typeof(Entity), "mProto")?.SetValue(__instance, clone);
                return false;
            }
            catch (Exception e)
            {
                if (Plugin.Verbose.Value) Plugin.Log.LogWarning("item deserialize: " + e.Message);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(Weapon), "DeserializeProto")]
    internal static class PatchWeaponDeserializeProto
    {
        private static bool Prefix(Weapon __instance, JSon.JNode node)
        {
            try
            {
                var clone = Plugin.FindClone(node?["proto"]?.Value);
                if (clone == null) return true;
                AccessTools.Field(typeof(Entity), "mProto")?.SetValue(__instance, clone);
                AccessTools.Method(typeof(Weapon), "CreateWeaponModes")?.Invoke(__instance, null);
                return false;
            }
            catch (Exception e)
            {
                if (Plugin.Verbose.Value) Plugin.Log.LogWarning("weapon deserialize: " + e.Message);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(WeaponMod), "DeserializeProto")]
    internal static class PatchWeaponModDeserializeProto
    {
        private static bool Prefix(WeaponMod __instance, JSon.JNode node)
        {
            try
            {
                var clone = Plugin.FindClone(node?["proto"]?.Value);
                if (clone == null) return true;
                AccessTools.Field(typeof(Entity), "mProto")?.SetValue(__instance, clone);
                return false;
            }
            catch (Exception e)
            {
                if (Plugin.Verbose.Value) Plugin.Log.LogWarning("weaponmod deserialize: " + e.Message);
                return true;
            }
        }
    }

    // ---------- 武器读档：修正已装配件 ----------

    [HarmonyPatch(typeof(Weapon), "Deserialize")]
    internal static class PatchWeaponDeserialize
    {
        private static void Prefix(Weapon __instance, JSon.JNode node)
        {
            Plugin.CurrentWeaponNode = node;
        }

        private static void Postfix(Weapon __instance, JSon.JNode node)
        {
            try
            {
                var arr = node?["installs"];
                if (arr == null || arr.Count == 0) return;

                var f = AccessTools.Field(typeof(Weapon), "installs");
                var installs = f?.GetValue(__instance) as WeaponModProto[];
                if (installs == null) return;

                int changed = 0;
                var count = Math.Min(arr.Count, installs.Length);
                for (int i = 0; i < count; i++)
                {
                    var clone = Plugin.FindClone(arr[i]?.Value);
                    if (clone != null && !ReferenceEquals(installs[i], clone))
                    {
                        installs[i] = clone;
                        changed++;
                    }
                }
                if (changed > 0) f.SetValue(__instance, installs);
            }
            catch (Exception e) { if (Plugin.Verbose.Value) Plugin.Log.LogWarning("weapon installs: " + e.Message); }
            finally { Plugin.CurrentWeaponNode = null; }
        }
    }

    // Weapon.Deserialize 原版在填完 installs 后会立即调用 CreateWeaponModes；
    // 自定义配件在上面那一刻仍是 null（游戏按资产名找不到克隆体），
    // CreateWeaponModes 会访问 null 的原型而抛 NullReferenceException。
    // 这里在 CreateWeaponModes 之前用 JSON 里的名字把 null 槽位换成克隆体。
    [HarmonyPatch(typeof(Weapon), "CreateWeaponModes")]
    internal static class PatchWeaponCreateWeaponModes
    {
        private static void Prefix(Weapon __instance)
        {
            try
            {
                var node = Plugin.CurrentWeaponNode;
                if (node == null) return;
                var arr = node["installs"];
                if (arr == null || arr.Count == 0) return;

                var f = AccessTools.Field(typeof(Weapon), "installs");
                var installs = f?.GetValue(__instance) as WeaponModProto[];
                if (installs == null) return;

                var count = Math.Min(arr.Count, installs.Length);
                int changed = 0;
                for (int i = 0; i < count; i++)
                {
                    if (installs[i] != null) continue;
                    var clone = Plugin.FindClone(arr[i]?.Value);
                    if (clone == null) continue;
                    installs[i] = clone;
                    changed++;
                }
                if (changed > 0) f.SetValue(__instance, installs);
            }
            catch (Exception e) { if (Plugin.Verbose.Value) Plugin.Log.LogWarning("pre-create modes: " + e.Message); }
        }
    }

    // ---------- 导出铸补配方（调试用） ----------
    [HarmonyPatch(typeof(InventoryHUD), "LoadCrafts")]
    internal static class PatchLoadCraftsDump
    {
        private static void Postfix(InventoryHUD __instance)
        {
            if (Plugin.DumpWeapons.Value) Plugin.DumpWeaponData();
            if (!Plugin.DumpCrafts.Value) return;
            try
            {
                var crafts = AccessTools.Field(typeof(InventoryHUD), "crafts")?.GetValue(__instance) as CraftProto[];
                if (crafts == null) return;
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("name,result,resultType,resultCount,difficult,Tier,TimeInMin,ingredients,dependencies");
                foreach (var c in crafts)
                {
                    if (c == null) continue;
                    string name = c.name;
                    var result = Field<ItemProtoRef>(c, "result");
                    string resName = result?.Get()?.name ?? "";
                    string resType = result?.Get()?.GetType().Name ?? "";
                    int resultCount = Field<int>(c, "resultCount");
                    int difficult = Field<int>(c, "difficult");
                    int tier = Field<int>(c, "Tier");
                    int time = Field<int>(c, "TimeInMin");
                    var ings = Field<CraftProto.Ingredient[]>(c, "ingredients") ?? new CraftProto.Ingredient[0];
                    var ingParts = new List<string>();
                    foreach (var ing in ings)
                    {
                        if (ing == null) continue;
                        var vars = Field<ItemProtoRef[]>(ing, "variants") ?? new ItemProtoRef[0];
                        var vnames = vars.Select(v => v?.Get()?.name ?? "").Where(x => x.Length > 0);
                        ingParts.Add(Field<int>(ing, "count") + "x[" + string.Join("|", vnames) + "]consumable=" + Field<bool>(ing, "consumable") + ",damaged=" + Field<bool>(ing, "canBeDamaged"));
                    }
                    var deps = Field<CraftProtoRef[]>(c, "dependencies") ?? new CraftProtoRef[0];
                    var dnames = deps.Select(d => d?.Get()?.name ?? "").Where(x => x.Length > 0);
                    sb.AppendLine(string.Join(",", Csv(name), Csv(resName), Csv(resType), resultCount, difficult, tier, time, Csv(string.Join(" ; ", ingParts)), Csv(string.Join("|", dnames))));
                }
                string path = Path.Combine(Path.GetDirectoryName(Plugin.ManifestPath) ?? ".", "..", "crafts.csv");
                File.WriteAllText(path, sb.ToString(), new System.Text.UTF8Encoding(false));
                Plugin.Log.LogInfo("[配方导出] " + path + " (" + crafts.Length + " 条)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[配方导出] 失败: " + e); }
        }
        private static string Csv(string v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        private static T Field<T>(object o, string name)
        {
            var f = AccessTools.Field(o.GetType(), name);
            if (f == null) return default;
            var v = f.GetValue(o);
            return v is T t ? t : default;
        }
    }


    internal static class CraftBuilder
    {
            internal static string CraftsPath;
            internal sealed class IngredientDef { public int Count = 1; public List<string> Variants = new List<string>(); }
            internal sealed class CraftDef
            {
                public string Name, Result;
                public int ResultCount = 1, Tier = 1, Difficulty = 30, TimeInMin = 30, Exp = 0;
                public bool Enabled = true;
                public List<IngredientDef> Ingredients = new List<IngredientDef>();
            }
            internal static readonly List<CraftDef> CraftDefs = new List<CraftDef>();
            internal static readonly List<CraftProto> CustomCrafts = new List<CraftProto>();
            internal static readonly HashSet<CraftProto> CustomCraftSet = new HashSet<CraftProto>();
        internal static readonly Dictionary<CraftProto, CraftDef> CraftByProto = new Dictionary<CraftProto, CraftDef>();
        internal static CraftProto CurrentCraft;
            private static readonly Dictionary<string, ItemProto> _itemProtos = new Dictionary<string, ItemProto>(StringComparer.OrdinalIgnoreCase);
            private static bool _itemProtosLoaded;
            private static bool _customCraftsBuilt;

        internal static void Init(string manifestPath)
        {
            CraftsPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(manifestPath), "crafts.ini");
            LoadCraftsManifest();
        }

        // ---------- 铸补配方（crafts.ini） ----------

        private const string CraftsHeader = @"# Attachment Plus 铸补配方清单
# 每条配方一节，节名任意（仅用于区分）。字段：
#   Result       = attachments.ini 里的配件节名（或原版 ItemProto 原型名）
#   ResultCount  = 产物数量（默认 1）
#   Tier         = 配方等级 0..4（默认 1；有对应铸补专精/已学会时才显示，本插件会强制显示）
#   Difficulty   = 难度 1..90（越大越难；影响界面几率显示与成功率）
#   TimeInMin    = 制作耗时（分钟，默认 30；会通过 Game.ScrollTime 推进世界时间）
#   Exp          = 本配方额外奖励经验（默认 0；原版基础经验由成功率自动计算，见说明）
#   Ingredients  = 食材，格式 名称=数量，逗号分隔；可用 | 表示替代物品，如 Wires|Rope=2
#                  常见材料：Wastemetal（废金属）、Wires（电线）、Tape（胶带）、ToolBox（工具箱，不消耗）、
#                  Nails（钉子）、Wood（原木）、Rope（绳子）、Rubber（橡胶）
#   Enabled      = true/false（默认 true）
#
# 改完清单重启游戏；配件 Result 必须在 attachments.ini 中存在，材料名必须存在于游戏物品原型中。

";
        private static void EnsureCraftsManifest()
        {
            try
            {
                if (File.Exists(CraftsPath)) return;
                var sb = new System.Text.StringBuilder();
                sb.Append(CraftsHeader);
                foreach (var d in Plugin.Defs)
                {
                    if (!d.Enabled) continue;
                    int skill = d.MinSkillMount >= 0 ? d.MinSkillMount : 40;
                    string tier, diff, time, ings;
                    if (skill <= 40) { tier = "1"; diff = "30"; time = "30"; ings = "Wastemetal=2,Wires=1,Tape=1"; }
                    else if (skill <= 60) { tier = "2"; diff = "50"; time = "60"; ings = "Wastemetal=3,Wires=2,ToolBox=1"; }
                    else { tier = "3"; diff = "70"; time = "90"; ings = "Wastemetal=4,Wires=2,ToolBox=1,Nails=2"; }
                    sb.AppendLine("[" + d.Name + "_craft]");
                    sb.AppendLine("Result = " + d.Name);
                    sb.AppendLine("ResultCount = 1");
                    sb.AppendLine("Tier = " + tier);
                    sb.AppendLine("Difficulty = " + diff);
                    sb.AppendLine("TimeInMin = " + time);
                    sb.AppendLine("Exp = 0");
                    sb.AppendLine("Ingredients = " + ings);
                    sb.AppendLine("Enabled = true");
                    sb.AppendLine();
                }
                File.WriteAllText(CraftsPath, sb.ToString(), new System.Text.UTF8Encoding(false));
            }
            catch (Exception e) { if (Plugin.Verbose.Value) Plugin.Log.LogWarning("crafts.ini 生成失败: " + e.Message); }
        }

        private static void LoadCraftsManifest()
        {
            try
            {
                EnsureCraftsManifest();
                CraftDefs.Clear();
                if (!File.Exists(CraftsPath)) return;
                var lines = File.ReadAllLines(CraftsPath, System.Text.Encoding.UTF8);
                CraftDef cur = null;
                foreach (var raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                    if (line[0] == '[' && line[line.Length - 1] == ']')
                    {
                        cur = new CraftDef { Name = line.Substring(1, line.Length - 2).Trim() };
                        CraftDefs.Add(cur);
                        continue;
                    }
                    if (cur == null) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "result": cur.Result = v; break;
                        case "resultcount": int.TryParse(v, out cur.ResultCount); if (cur.ResultCount < 1) cur.ResultCount = 1; break;
                        case "tier": int.TryParse(v, out cur.Tier); break;
                        case "difficulty": int.TryParse(v, out cur.Difficulty); break;
                        case "timeinmin": int.TryParse(v, out cur.TimeInMin); break;
                        case "exp": int.TryParse(v, out cur.Exp); if (cur.Exp < 0) cur.Exp = 0; break;
                        case "enabled": cur.Enabled = !string.Equals(v, "false", StringComparison.OrdinalIgnoreCase) && v != "0"; break;
                        case "ingredients":
                            cur.Ingredients.Clear();
                            foreach (var part in v.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                            {
                                int e2 = part.IndexOf('=');
                                if (e2 <= 0) continue;
                                var ids = new IngredientDef();
                                if (!int.TryParse(part.Substring(e2 + 1).Trim(), out ids.Count) || ids.Count < 1) ids.Count = 1;
                                foreach (var vn in part.Substring(0, e2).Split('|'))
                                {
                                    var nm = vn.Trim();
                                    if (nm.Length > 0) ids.Variants.Add(nm);
                                }
                                if (ids.Variants.Count > 0) cur.Ingredients.Add(ids);
                            }
                            break;
                    }
                }
                if (Plugin.Verbose.Value) Plugin.Log.LogInfo("已读取 crafts.ini：" + CraftDefs.Count + " 条配方");
            }
            catch (Exception e) { Plugin.Log.LogWarning("crafts.ini 读取失败: " + e.Message); }
        }

        private static FieldInfo FindField(Type t, string name)
        {
            for (var x = t; x != null; x = x.BaseType)
            {
                var f = x.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f;
            }
            return null;
        }

        private static ItemProtoRef MakeItemRef(ItemProto proto)
        {
            var r = new ItemProtoRef();
            FindField(typeof(ItemProtoRef), "cache")?.SetValue(r, proto);
            FindField(typeof(ItemProtoRef), "path")?.SetValue(r, "");
            return r;
        }

        private static readonly string[] ProtoPrefixes =
        {
            "Entities/Item/", "Entities/Weapon/", "Entities/Ammo/", "Entities/Consumable/",
            "Entities/Uniform/", "Entities/Explosive/", "Entities/WeaponMod/", "Entities/Clothes/",
            "Entities/Memo/", "Entities/PWA/"
        };

        private static ItemProto FindItemProto(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var c = Plugin.FindClone(name);
            if (c != null) return c;
            if (_itemProtos.TryGetValue(name, out var cached)) return cached;
            foreach (var prefix in ProtoPrefixes)
            {
                try
                {
                    var loaded = ResourceManager.Load<ItemProto>(prefix + name, ".asset");
                    if (loaded != null) { _itemProtos[name] = loaded; return loaded; }
                }
                catch { }
            }
            if (Plugin.Verbose.Value) Plugin.Log.LogWarning("[配方] 未找到物品原型 " + name);
            return null;
        }

        internal static void EnsureCustomCrafts()
        {
            if (_customCraftsBuilt) return;
            if (CraftDefs.Count == 0) return;
            if (Plugin.Clones.Count == 0) return;
            _customCraftsBuilt = true;
            try
            {
                CraftProto templateCraft = null;
                try { templateCraft = ResourceManager.Load<CraftProto>("Entities/Craft/Pipe_Pistol_2", ".asset"); } catch { }
                if (templateCraft == null)
                {
                    var all = ResourceManager.LoadAll<CraftProto>("Entities/Craft", ".asset");
                    if (all != null && all.Length > 0) templateCraft = all[0];
                }
                if (templateCraft == null) { Plugin.Log.LogWarning("[配方] 找不到模板 CraftProto"); return; }
                foreach (var cd in CraftDefs)
                {
                    if (!cd.Enabled) continue;
                    var result = FindItemProto(cd.Result);
                    if (result == null) { Plugin.Log.LogWarning("[配方] 跳过 " + cd.Name + "：Result 不存在 " + cd.Result); continue; }
                    var ings = new List<CraftProto.Ingredient>();
                    bool bad = false;
                    foreach (var ig in cd.Ingredients)
                    {
                        var variants = new List<ItemProtoRef>();
                        foreach (var vn in ig.Variants)
                        {
                            var p = FindItemProto(vn);
                            if (p == null) { Plugin.Log.LogWarning("[配方] 跳过 " + cd.Name + "：材料不存在 " + vn); bad = true; break; }
                            variants.Add(MakeItemRef(p));
                        }
                        if (bad) break;
                        var ing = new CraftProto.Ingredient();
                        FindField(typeof(CraftProto.Ingredient), "count")?.SetValue(ing, ig.Count);
                        FindField(typeof(CraftProto.Ingredient), "variants")?.SetValue(ing, variants.ToArray());
                        bool tool = ig.Variants.All(v => string.Equals(v, "ToolBox", StringComparison.OrdinalIgnoreCase));
                        FindField(typeof(CraftProto.Ingredient), "consumable")?.SetValue(ing, !tool);
                        FindField(typeof(CraftProto.Ingredient), "canBeDamaged")?.SetValue(ing, true);
                        ings.Add(ing);
                    }
                    if (bad || ings.Count == 0) { Plugin.Log.LogWarning("[配方] 跳过 " + cd.Name + "：没有有效食材"); continue; }
                    var craft = UnityEngine.Object.Instantiate(templateCraft);
                    craft.name = "craft_" + cd.Name;
                    FindField(typeof(CraftProto), "result")?.SetValue(craft, MakeItemRef(result));
                    FindField(typeof(CraftProto), "resultCount")?.SetValue(craft, Math.Max(1, cd.ResultCount));
                    FindField(typeof(CraftProto), "difficult")?.SetValue(craft, cd.Difficulty);
                    FindField(typeof(CraftProto), "Tier")?.SetValue(craft, cd.Tier);
                    FindField(typeof(CraftProto), "TimeInMin")?.SetValue(craft, cd.TimeInMin);
                    FindField(typeof(CraftProto), "ingredients")?.SetValue(craft, ings.ToArray());
                    var depField = FindField(typeof(CraftProto), "dependencies");
                    depField?.SetValue(craft, Array.CreateInstance(typeof(CraftProtoRef), 0));
                    CustomCrafts.Add(craft);
                    CustomCraftSet.Add(craft);
                    CraftByProto[craft] = cd;
                    if (Plugin.Verbose.Value) Plugin.Log.LogInfo("[配方] 已添加 " + cd.Name + " -> " + cd.Result);
                }
                Plugin.Log.LogInfo("[配方] 已注入 " + CustomCrafts.Count + " 条自定义铸补配方");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[配方] 构建失败: " + e); }
        }

        internal static CraftProto[] BaseCraftsWithCustom(string path, string ext)
        {
            var baseCrafts = ResourceManager.LoadAll<CraftProto>(path, ext);
            try { EnsureCustomCrafts(); } catch { }
            if (CustomCrafts.Count == 0) return baseCrafts;
            var list = new List<CraftProto>(baseCrafts.Length + CustomCrafts.Count);
            list.AddRange(baseCrafts);
            list.AddRange(CustomCrafts);
            return list.ToArray();
        }

        internal static int AddCraftExp(Game game, int exp, bool flag)
        {
            int bonus = 0;
            var c = CurrentCraft;
            if (c != null && CraftByProto.TryGetValue(c, out var cd) && cd.Exp > 0) bonus = cd.Exp;
            return game.AddExp(exp + bonus, flag);
        }

        internal static int GetCraftGroup(ItemProto proto)
        {
            if (proto is WeaponModProto) return 5;   // 自定义「配件」分组
            if (proto is UniformProto) return 3;
            if (proto is WeaponProto) return 1;
            if (proto is ConsumableProto) return 4;
            if (proto is AmmoProto) return 2;
            return 0;
        }

        internal static int SorterGroup(ItemProto proto)
        {
            int g = GetCraftGroup(proto);
            return g == 0 ? 6 : g;   // 原版未分组配方排到最后（在配件组之后）
        }

        internal static int LoadCraftGroup(ItemProto proto)
        {
            int g = GetCraftGroup(proto);
            return g == 0 ? 5 : g;   // 建标题时不为其生成标题，避免出现 craft.group.None
        }

        internal static IEnumerable<CodeInstruction> PatchCraftGroupCalls(IEnumerable<CodeInstruction> instructions, string helperName = null)
        {
            var target = AccessTools.Method(typeof(CraftBuilder), helperName ?? nameof(CraftBuilder.GetCraftGroup));
            foreach (var ins in instructions)
            {
                if (ins.operand is MethodInfo g && g.Name == "GetCraftGroup" && g.DeclaringType == typeof(InventoryHUD))
                    yield return new CodeInstruction(OpCodes.Call, target);
                else yield return ins;
            }
        }
    }

    // ---------- 铸补配方注入（替换 LoadAll<CraftProto> 调用） ----------
    [HarmonyPatch(typeof(InventoryHUD), "LoadCrafts")]
    internal static class PatchInventoryLoadCrafts
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var replacement = AccessTools.Method(typeof(CraftBuilder), nameof(CraftBuilder.BaseCraftsWithCustom));
            var rewritten = new List<CodeInstruction>();
            foreach (var ins in instructions)
            {
                if (ins.operand is MethodInfo mi && mi.Name == "LoadAll" && mi.IsGenericMethod
                    && mi.GetGenericArguments().Length == 1 && mi.GetGenericArguments()[0] == typeof(CraftProto))
                    rewritten.Add(new CodeInstruction(OpCodes.Call, replacement));
                else
                    rewritten.Add(ins);
            }
            return CraftBuilder.PatchCraftGroupCalls(rewritten, nameof(CraftBuilder.LoadCraftGroup));
        }

        private static void Postfix(InventoryHUD __instance)
        {
            // 原版未分组配方（组 0）没有标题按钮，任何分组点击都会把它们隐藏；
            // 这里让 bit0 始终处于开启状态，保持它们像原版一样一直可见。
            var f = AccessTools.Field(typeof(InventoryHUD), "_craftGroupMask");
            if (f != null) f.SetValue(__instance, (int)f.GetValue(__instance) | 1);
            try { AccessTools.Method(typeof(InventoryHUD), "InvalidateCraftItems")?.Invoke(__instance, null); } catch { }
        }
    }

    // 直接改写 InventoryHUD.GetCraftGroup 本身：让 LoadCrafts、排序器、
    // InvalidateCraftItems 和 MakeCraft 所有调用点都拿到同一套分组（配件=5）。
    [HarmonyPatch(typeof(InventoryHUD), "GetCraftGroup")]
    internal static class PatchGetCraftGroupImpl
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var list = instructions.ToList();
            if (list.Count == 0) return list;
            var label = new Label();
            list[0].labels.Add(label);
            var prefix = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Isinst, typeof(WeaponModProto)),
                new CodeInstruction(OpCodes.Brfalse, label),
                new CodeInstruction(OpCodes.Ldc_I4_5),
                new CodeInstruction(OpCodes.Ret)
            };
            return prefix.Concat(list);
        }
    }

    [HarmonyPatch]
    internal static class PatchCraftSorter
    {
        private static MethodBase TargetMethod()
        {
            var t = AccessTools.Inner(typeof(InventoryHUD), "CraftProtoDifficultSorter");
            return t == null ? null : AccessTools.Method(t, "Compare");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            return CraftBuilder.PatchCraftGroupCalls(instructions, nameof(CraftBuilder.SorterGroup));
        }
    }

    [HarmonyPatch(typeof(InventoryHUD), "MakeCraft", new[] { typeof(List<InventorySlot>) })]
    internal static class PatchMakeCraftExp
    {
        private static void Prefix(InventoryHUD __instance)
        {
            try
            {
                var f = AccessTools.Field(typeof(InventoryHUD), "_craft");
                CraftBuilder.CurrentCraft = f?.GetValue(__instance) as CraftProto;
            }
            catch { }
        }

        private static void Postfix()
        {
            CraftBuilder.CurrentCraft = null;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var target = AccessTools.Method(typeof(Game), "AddExp");
            var replacement = AccessTools.Method(typeof(CraftBuilder), nameof(CraftBuilder.AddCraftExp));
            foreach (var ins in instructions)
            {
                if (ins.operand is MethodInfo mi && mi == target)
                    yield return new CodeInstruction(OpCodes.Call, replacement);
                else
                    yield return ins;
            }
        }
    }

    [HarmonyPatch(typeof(Game), "HasRecipe")]
    internal static class PatchGameHasRecipe
    {
        private static bool Prefix(CraftProto __0, ref bool __result)
        {
            if (__0 != null && CraftBuilder.CustomCraftSet.Contains(__0))
            {
                __result = true;
                return false;
            }
            return true;
        }
    }

    // ---------- 控制台 AddItem ----------

    [HarmonyPatch(typeof(Console), "CreateItem")]
    internal static class PatchConsoleCreateItem
    {
        private static bool Prefix(string __0, ref Item __result)
        {
            try
            {
                var item = Plugin.GetItemForConsole(__0);
                if (item == null) return true;
                __result = item;
                return false;
            }
            catch { return true; }
        }
    }

    // ---------- 配件槽位：并入 UnlimitedAttachmentSlot 的 5 槽逻辑 + 近战特例 ----------

    [HarmonyPatch(typeof(InventoryHUD), "BeginItemMenu")]
    internal static class PatchBeginItemMenu
    {
        private static void Prefix(ref ItemMenuHUD.MenuType __0, InventorySlot __1)
        {
            try
            {
                if (__1 != null && __1.Item is Weapon)
                    __0 |= (ItemMenuHUD.MenuType)16;   // MenuType.Modify
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(WeaponProto), "IndexOfAttachment")]
    internal static class PatchIndexOfAttachment
    {
        private static bool Prefix(WeaponProto __instance, int idx, ref int __result)
        {
            try
            {
                bool melee = __instance.weaponTypeEx == WeaponTypeEx.Cold || __instance.weaponTypeEx == WeaponTypeEx.Unarmed;
                var types = (WeaponProto.AttachmentType[])Enum.GetValues(typeof(WeaponProto.AttachmentType));
                int presentCount = 0;
                for (int i = 0; i < types.Length; i++)
                {
                    var v = types[i];
                    bool present;
                    if (melee)
                    {
                        // 近战/拳：只保留 补偿器(Muzzle) 与 握把(Grip)；
                        // 带弹药的近战/拳类（如 Glove_Gun 9mm 手枪手套）额外保留 弹匣(Magazine)
                        bool hasAmmo = __instance.Ammo != null && !string.IsNullOrEmpty(__instance.Ammo.path);
                        present = v == WeaponProto.AttachmentType.Muzzle || v == WeaponProto.AttachmentType.Grip
                                  || (hasAmmo && v == WeaponProto.AttachmentType.Magazine);
                    }
                    else
                    {
                        // 远程：与原 UnlimitedAttachmentSlot 一致——除枪管(Barrel)/握把(Grip)外全部补齐；
                        // 枪管/握把仅在武器原型自身已有时显示
                        bool native = (__instance.Attachments & v) == v;
                        present = native || (v != WeaponProto.AttachmentType.Barrel && v != WeaponProto.AttachmentType.Grip);
                    }
                    if (!present) continue;
                    // 返回的是枚举顺序下标（0..6），与 WeaponModType 数值一致；不能返回 AttachmentType 的位标志值
                    if (presentCount == idx) { __result = i; return false; }
                    presentCount++;
                }
                __result = -1;
                return false;
            }
            catch { return true; }
        }
    }
}
