using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace CraftingPerks
{
    [BepInPlugin(GUID, "Perk Growth Tweaks", "2.0.2")]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "com.julian.craftingperks";

        // 枪械学院
        public static ConfigEntry<int> CraftDamageStep;
        public static ConfigEntry<int> CraftDamageCap;

        // 成长曲线
        public static ConfigEntry<int> Per2LevelStep;
        public static ConfigEntry<int> Per3LevelStep;
        public static ConfigEntry<int> Per1LevelStep;
        public static ConfigEntry<int> CapMultiplier;

        // 深口袋
        public static ConfigEntry<int> PocketWeightStep;
        public static ConfigEntry<bool> PocketWeightUncapped;

        // 行动点
        public static ConfigEntry<int> SwordThreshold;
        public static ConfigEntry<int> QuickDrawThreshold;
        public static ConfigEntry<int> ArrowRainThreshold;
        public static ConfigEntry<int> APReduce;
        public static ConfigEntry<int> AdrenalineHpPercent;
        public static ConfigEntry<int> AdrenalineAp;

        // 射程
        public static ConfigEntry<int> RangeBonusMultiplier;

        // VIP
        public static ConfigEntry<int> VipPercent;

        public static ConfigEntry<bool> Verbose;

        internal static BepInEx.Logging.ManualLogSource Log;

        private static int TotalSites, Per2Sites, Per3Sites, Per1Sites;

        void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            CraftDamageStep = Config.Bind("Gunsmith", "CraftDamageStep", 6,
                "「枪械学院」每 2 级 +N%（原版 1）。");
            CraftDamageCap = Config.Bind("Gunsmith", "CraftDamageCap", 0,
                "「枪械学院」上限（%）。0 = 不设上限。");

            Per2LevelStep = Config.Bind("Growth", "Per2LevelStep", 2,
                "「每升两级 +1%」类：步长倍率。2 = 每两级 +2%。");
            Per3LevelStep = Config.Bind("Growth", "Per3LevelStep", 3,
                "「每升三级 +1%」类：步长倍率。");
            Per1LevelStep = Config.Bind("Growth", "Per1LevelStep", 2,
                "「每升一级 +X%」类：步长倍率。");
            CapMultiplier = Config.Bind("Growth", "CapMultiplier", 2,
                "在步长之外额外放大上限。1 = 不改上限常量（推荐）。");

            PocketWeightStep = Config.Bind("Pocket", "PocketWeightStep", 10,
                "「深口袋」每级负重（公斤）倍率。5 = 每级 +5 公斤。");
            PocketWeightUncapped = Config.Bind("Pocket", "PocketWeightUncapped", true,
                "「深口袋」负重是否取消上限。true = 无上限。");

            SwordThreshold = Config.Bind("APCost", "SwordThreshold", 2,
                "「剑圣」触发阈值（原版 3）。");
            QuickDrawThreshold = Config.Bind("APCost", "QuickDrawThreshold", 3,
                "「快速拔枪」触发阈值（原版 4）。");
            ArrowRainThreshold = Config.Bind("APCost", "ArrowRainThreshold", 2,
                "「箭雨」触发阈值（原版 3）。");
            APReduce = Config.Bind("APCost", "APReduce", 2,
                "上述 AP 类能力每次减少的行动点（原版 1）。");
            AdrenalineHpPercent = Config.Bind("APCost", "AdrenalineHpPercent", 60,
                "「肾上腺素冲击」触发血量百分比（原版 50）。");
            AdrenalineAp = Config.Bind("APCost", "AdrenalineAp", 3,
                "「肾上腺素冲击」每回合额外行动点（原版 2）。");

            RangeBonusMultiplier = Config.Bind("Range", "RangeBonusMultiplier", 2,
                "固定射程加成倍率：弹道专家(+3)、火箭弹(+4)、投掷射程(+1)、膂力过人(×2)。");

            VipPercent = Config.Bind("VIP", "VipPercent", 80,
                "「VIP」稀有物品概率（%）。原版固定 15。");

            Verbose = Config.Bind("Debug", "Verbose", false,
                "输出详细日志。");

            try
            {
                var h = new Harmony(GUID);
                int methods = PatchGrowthMethods(h);
                methods += PatchVip(h) ? 1 : 0;
                methods += PatchDesc(h) ? 1 : 0;
                methods += PatchDescTranspiler(h) ? 1 : 0;
                methods += PatchAP(h) ? 1 : 0;
                methods += PatchRange(h) ? 1 : 0;

                Log.LogInfo("Perk Growth Tweaks 2.0.2 已加载（枪械学院 每两级 +"
                            + CraftDamageStep.Value + "% / 上限 "
                            + (CraftDamageCap.Value <= 0 ? "无" : CraftDamageCap.Value.ToString())
                            + "%，每两级 ×" + Per2LevelStep.Value + "，每三级 ×" + Per3LevelStep.Value
                            + "，每级 ×" + Per1LevelStep.Value
                            + "，VIP " + VipPercent.Value + "%，挂载 " + methods + " 个方法）。");
            }
            catch (Exception e)
            {
                Log.LogError("初始化失败：" + e);
            }
        }

        // ---------------- 目标方法列表 ----------------

        private static readonly Dictionary<string, string[]> Targets = new Dictionary<string, string[]>
        {
            { "CharacterComponent", new[] { "CalculateAttackResult", "OnDrop", "CanSteal" } },
            { "Character", new[] { "CollectModifiers" } },
            { "CharacterProtoStats", new[] { "GetMutableModifiers" } },
            { "Game", new[] { "ExplosionDamage", "ScrollTime", "ExplosionNode" } },
            { "Weapon", new[] { "GetChance" } },
            { "PlayerControl", new[] { "OnUpdate" } },
            { "AIControl", new[] { "GetBestTarget" } },
            { "Effect", new[] { "Apply" } },
            { "WeaponProto+Mode", new[] { "GetRange" } },
        };

        private static int PatchGrowthMethods(Harmony h)
        {
            var mi = typeof(Plugin).GetMethod(nameof(GrowthTranspiler), BindingFlags.Static | BindingFlags.NonPublic);
            var hm = new HarmonyMethod(mi);
            int n = 0;

            var asm = typeof(CharacterComponent).Assembly;
            foreach (var t in asm.GetTypes())
            {
                if (!Targets.TryGetValue(t.FullName ?? "", out var names)) continue;

                foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Static |
                                              BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!names.Contains(m.Name)) continue;
                    try
                    {
                        h.Patch(m, transpiler: hm);
                        n++;
                        if (Verbose.Value) Log.LogInfo("[挂载] " + t.FullName + "::" + m.Name);
                    }
                    catch (Exception e)
                    {
                        Log.LogWarning("[挂载失败] " + t.FullName + "::" + m.Name + " : " + e.Message);
                    }
                }
            }

            Log.LogInfo("[扫描] 等级成长公式 " + TotalSites + " 处（每两级 " + Per2Sites
                        + "，每三级 " + Per3Sites + "，每级 " + Per1Sites + "）");
            return n;
        }

        // ---------------- 通用工具 ----------------

        private static bool IsCall(CodeInstruction c)
            => c.opcode == OpCodes.Call || c.opcode == OpCodes.Callvirt;

        private static bool NameIs(CodeInstruction c, string name)
        {
            if (c.operand is MethodInfo mi) return mi.Name == name;
            return c.operand != null && c.operand.ToString().EndsWith("::" + name + "()");
        }

        private static bool IsMin(CodeInstruction c)
        {
            if (c.opcode != OpCodes.Call) return false;
            if (c.operand is MethodInfo mi)
                return mi.Name == "Min" && mi.DeclaringType != null && mi.DeclaringType.Name == "Mathf";
            return c.operand != null && c.operand.ToString().Contains("Mathf::Min(System.Int32,System.Int32)");
        }

        private static bool IsLevelLoad(CodeInstruction c)
        {
            if (c.operand is MethodInfo mi && mi.Name == "get_Level") return true;
            if (c.operand is FieldInfo fi && fi.Name == "Level") return true;
            var s = c.operand?.ToString();
            return s != null && (s.EndsWith("::get_Level()") || s.EndsWith("::Level"));
        }

        private static bool IsLoad(CodeInstruction c)
        {
            var op = c.opcode;
            return op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Ldfld ||
                   op == OpCodes.Ldarg_0 || op == OpCodes.Ldarg_1 || op == OpCodes.Ldarg_2 ||
                   op == OpCodes.Ldarg_3 || op == OpCodes.Ldarg || op == OpCodes.Ldarg_S ||
                   op == OpCodes.Ldloc_0 || op == OpCodes.Ldloc_1 || op == OpCodes.Ldloc_2 ||
                   op == OpCodes.Ldloc_3 || op == OpCodes.Ldloc || op == OpCodes.Ldloc_S;
        }

        private static bool IsPerkCall(CodeInstruction c)
        {
            if (!IsCall(c)) return false;
            if (c.operand is MethodInfo mi)
                return mi.Name == "HasPerk" || mi.Name == "HasSkillPerk";
            var s = c.operand?.ToString();
            return s != null && (s.Contains("::HasPerk(") || s.Contains("::HasSkillPerk("));
        }

        private static bool IsSkillPerkCall(CodeInstruction c)
            => IsCall(c) && NameIs(c, "HasSkillPerk");

        private static int? ConstValue(CodeInstruction c)
        {
            var op = c.opcode;
            if (op == OpCodes.Ldc_I4_S) return (sbyte)c.operand;
            if (op == OpCodes.Ldc_I4) return (int)c.operand;
            if (op == OpCodes.Ldc_I4_M1) return -1;
            if (op == OpCodes.Ldc_I4_0) return 0;
            if (op == OpCodes.Ldc_I4_1) return 1;
            if (op == OpCodes.Ldc_I4_2) return 2;
            if (op == OpCodes.Ldc_I4_3) return 3;
            if (op == OpCodes.Ldc_I4_4) return 4;
            if (op == OpCodes.Ldc_I4_5) return 5;
            if (op == OpCodes.Ldc_I4_6) return 6;
            if (op == OpCodes.Ldc_I4_7) return 7;
            if (op == OpCodes.Ldc_I4_8) return 8;
            return null;
        }

        private static OpCode ConstOp(int v)
        {
            switch (v)
            {
                case -1: return OpCodes.Ldc_I4_M1;
                case 0: return OpCodes.Ldc_I4_0;
                case 1: return OpCodes.Ldc_I4_1;
                case 2: return OpCodes.Ldc_I4_2;
                case 3: return OpCodes.Ldc_I4_3;
                case 4: return OpCodes.Ldc_I4_4;
                case 5: return OpCodes.Ldc_I4_5;
                case 6: return OpCodes.Ldc_I4_6;
                case 7: return OpCodes.Ldc_I4_7;
                case 8: return OpCodes.Ldc_I4_8;
                default: return OpCodes.Ldc_I4;
            }
        }

        private static void SetConst(CodeInstruction c, int value)
        {
            c.opcode = ConstOp(value);
            c.operand = (c.opcode == OpCodes.Ldc_I4) ? (object)value : null;
        }

        private static int FindPerkId(List<CodeInstruction> list, int from, int back)
        {
            for (int j = from; j >= Math.Max(0, from - back); j--)
            {
                if (!IsPerkCall(list[j])) continue;
                for (int p = j - 1; p >= Math.Max(0, j - 4); p--)
                {
                    var v = ConstValue(list[p]);
                    if (v.HasValue) return v.Value;
                }
                return -1;
            }
            return -1;
        }

        // ---------------- 通用成长公式改写 ----------------

        private static IEnumerable<CodeInstruction> GrowthTranspiler(IEnumerable<CodeInstruction> input)
        {
            var list = input.ToList();
            var sites = new List<int>();
            for (int i = 0; i < list.Count; i++)
                if (IsMin(list[i])) sites.Add(i);

            if (sites.Count == 0) return list;

            int changed = 0, perTwo = 0, perThree = 0, perOne = 0;

            for (int k = sites.Count - 1; k >= 0; k--)
            {
                int minPos = sites[k];

                int levelPos = -1;
                for (int j = minPos - 1; j >= Math.Max(0, minPos - 16); j--)
                    if (IsLevelLoad(list[j])) { levelPos = j; break; }
                if (levelPos < 0) continue;

                int jj = levelPos - 1;
                while (jj >= 0 && IsLoad(list[jj])) jj--;
                if (jj < 0) continue;

                int capPos = -1;
                var atJj = ConstValue(list[jj]);
                if (atJj.HasValue)
                    capPos = (jj - 1 >= 0 && ConstValue(list[jj - 1]).HasValue) ? jj - 1 : jj;
                else if (jj - 1 >= 0 && ConstValue(list[jj - 1]).HasValue)
                    capPos = jj - 1;

                if (capPos < 0 || capPos >= minPos) continue;

                int div = 0;
                for (int j = levelPos; j < minPos; j++)
                    if (list[j].opcode == OpCodes.Div)
                    {
                        var dv = ConstValue(list[j - 1]);
                        if (dv.HasValue) div = dv.Value;
                    }

                int perkId = FindPerkId(list, levelPos, 80);
                int oldCap = ConstValue(list[capPos]) ?? 0;
                int newCap = oldCap, step = 1;
                bool weightSite = false;

                if (perkId == 229)
                {
                    newCap = CraftDamageCap.Value <= 0 ? 9999 : CraftDamageCap.Value;
                    step = Math.Max(1, CraftDamageStep.Value);
                }
                else if (perkId == 150 && IsCarryWeightSite(list, minPos))
                {
                    // 深口袋：负重按每级 PocketWeightStep 公斤算
                    newCap = PocketWeightUncapped.Value ? 9999 : oldCap;
                    step = Math.Max(1, PocketWeightStep.Value);
                    weightSite = true;
                }
                else
                {
                    newCap = oldCap * Math.Max(1, CapMultiplier.Value);

                    if (div >= 3) { step = Math.Max(1, Per3LevelStep.Value); perThree++; }
                    else if (div == 2) { step = Math.Max(1, Per2LevelStep.Value); perTwo++; }
                    else { step = Math.Max(1, Per1LevelStep.Value); perOne++; }
                }

                if (newCap != oldCap) SetConst(list[capPos], newCap);

                if (step != 1)
                {
                    list.Insert(minPos + 1, new CodeInstruction(OpCodes.Ldc_I4, step));
                    list.Insert(minPos + 2, new CodeInstruction(OpCodes.Mul));
                }

                changed++;
                if (Verbose.Value && !weightSite)
                    Log.LogInfo("[改写] Perk=" + perkId + " 上限 " + oldCap + " → " + newCap + "，步长 ×" + step);
            }

            TotalSites += changed;
            Per2Sites += perTwo;
            Per3Sites += perThree;
            Per1Sites += perOne;
            return list;
        }

        // 150「深口袋」有两条同形公式：CarryWeight(28) 与 HitPoints(32)
        private static bool IsCarryWeightSite(List<CodeInstruction> list, int minPos)
        {
            for (int j = minPos + 1; j < Math.Min(list.Count, minPos + 12); j++)
            {
                if (list[j].opcode == OpCodes.Ldfld && list[j].operand is FieldInfo fi && fi.Name == "_mutableModifiers")
                {
                    var v = ConstValue(list[j + 1]);
                    return v.HasValue && v.Value == 28;
                }
            }
            return false;
        }

        // ---------------- VIP ----------------

        private static bool PatchVip(Harmony h)
        {
            var t = AccessTools.TypeByName("InventorySetNode");
            var start = t == null ? null : AccessTools.GetDeclaredMethods(t).FirstOrDefault(m => m.Name == "Start");
            if (start == null) { Log.LogWarning("找不到 InventorySetNode.Start"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(VipTranspiler), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(start, transpiler: new HarmonyMethod(pf));
            return true;
        }

        private static IEnumerable<CodeInstruction> VipTranspiler(IEnumerable<CodeInstruction> input)
        {
            var list = input.ToList();
            int changed = 0;

            for (int i = 0; i + 3 < list.Count; i++)
            {
                var v = ConstValue(list[i]);
                if (!v.HasValue || v.Value != 15) continue;
                if (list[i + 1].opcode != OpCodes.Mul) continue;
                if (ConstValue(list[i + 2]) != 100) continue;
                if (list[i + 3].opcode != OpCodes.Div) continue;

                SetConst(list[i], Math.Max(0, VipPercent.Value));
                changed++;
            }

            Log.LogInfo("[扫描] VIP 常量改写 " + changed + " 处");
            return list;
        }

        // ---------------- 行动点 ----------------

        private static readonly HashSet<int> ReducePerks = new HashSet<int> { 40, 70, 96, 176, 188, 189, 204, 243, 248, 249 };

        private static bool _apLogged;

        private static bool IsApField(CodeInstruction c)
            => c.operand is FieldInfo fi && fi.Name == "AP";

        private static bool PatchAP(Harmony h)
        {
            var t = AccessTools.TypeByName("WeaponProto");
            var cost = t == null ? null : AccessTools.GetDeclaredMethods(t).FirstOrDefault(m => m.Name == "GetAPCost");
            if (cost == null) { Log.LogWarning("找不到 WeaponProto.GetAPCost"); return false; }

            var tf = typeof(Plugin).GetMethod(nameof(APCostTranspiler), BindingFlags.Static | BindingFlags.NonPublic);
            var cf = typeof(Plugin).GetMethod(nameof(APCostClamp), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(cost, transpiler: new HarmonyMethod(tf), postfix: new HarmonyMethod(cf));

            var cc = AccessTools.TypeByName("CharacterComponent");
            var turn = cc == null ? null : AccessTools.GetDeclaredMethods(cc).FirstOrDefault(m => m.Name == "TurnBegin");
            if (turn != null)
            {
                var af = typeof(Plugin).GetMethod(nameof(AdrenalineTranspiler), BindingFlags.Static | BindingFlags.NonPublic);
                h.Patch(turn, transpiler: new HarmonyMethod(af));
            }
            else Log.LogWarning("找不到 CharacterComponent.TurnBegin");

            return true;
        }

        private static void APCostClamp(ref int __result)
        {
            if (__result < 0) __result = 0;
        }

        private static IEnumerable<CodeInstruction> APCostTranspiler(IEnumerable<CodeInstruction> input)
        {
            var list = input.ToList();
            int curPerk = -1, reduceN = 0, threshN = 0;

            for (int i = 0; i < list.Count; i++)
            {
                if (IsPerkCall(list[i]))
                {
                    var v = ConstValue(list[i - 1]);
                    if (v.HasValue) curPerk = v.Value;
                    continue;
                }

                if (list[i].opcode == OpCodes.Sub && i >= 2 && ConstValue(list[i - 1]) == 1 && IsApField(list[i - 2])
                    && ReducePerks.Contains(curPerk))
                {
                    SetConst(list[i - 1], Math.Max(1, APReduce.Value));
                    reduceN++;
                    continue;
                }

                if ((list[i].opcode == OpCodes.Ble || list[i].opcode == OpCodes.Ble_S ||
                     list[i].opcode == OpCodes.Bge || list[i].opcode == OpCodes.Bge_S ||
                     list[i].opcode == OpCodes.Blt || list[i].opcode == OpCodes.Blt_S)
                    && i >= 4 && ConstValue(list[i - 1]).HasValue
                    && list[i - 2].opcode == OpCodes.Sub
                    && (list[i - 3].opcode == OpCodes.Ldloc_0 || list[i - 3].opcode == OpCodes.Ldloc)
                    && IsApField(list[i - 4]))
                {
                    int nt = curPerk == 176 ? SwordThreshold.Value
                           : curPerk == 188 ? QuickDrawThreshold.Value
                           : curPerk == 248 ? ArrowRainThreshold.Value : -1;
                    if (nt > 0 && ConstValue(list[i - 1]) != nt)
                    {
                        SetConst(list[i - 1], nt);
                        threshN++;
                    }
                }
            }

            if (!_apLogged)
            {
                Log.LogInfo("[扫描] AP 消耗：减量 " + reduceN + " 处，阈值 " + threshN + " 处");
                _apLogged = true;
            }
            return list;
        }

        private static IEnumerable<CodeInstruction> AdrenalineTranspiler(IEnumerable<CodeInstruction> input)
        {
            var list = input.ToList();
            int hpN = 0, apN = 0, curPerk = -1;

            for (int i = 0; i + 3 < list.Count; i++)
            {
                if (IsPerkCall(list[i]))
                {
                    var pv = ConstValue(list[i - 1]);
                    if (pv.HasValue) curPerk = pv.Value;
                    continue;
                }
                if (curPerk != 23 && curPerk != 171) continue;

                if (NameIs(list[i], "get_AP") && ConstValue(list[i + 1]) == 2 &&
                    list[i + 2].opcode == OpCodes.Add && NameIs(list[i + 3], "set_AP"))
                {
                    SetConst(list[i + 1], Math.Max(1, AdrenalineAp.Value));
                    apN++;
                    continue;
                }

                if (NameIs(list[i], "get_HitPoints") && ConstValue(list[i + 1]) == 2 &&
                    list[i + 2].opcode == OpCodes.Div)
                {
                    int pct = Math.Max(1, Math.Min(99, AdrenalineHpPercent.Value));
                    SetConst(list[i + 1], pct);
                    list[i + 2].opcode = OpCodes.Mul;
                    list[i + 2].operand = null;
                    list.Insert(i + 3, new CodeInstruction(OpCodes.Ldc_I4, 100));
                    list.Insert(i + 4, new CodeInstruction(OpCodes.Div));
                    hpN++;
                    i += 4;
                }
            }

            Log.LogInfo("[扫描] 肾上腺素冲击：阈值 " + hpN + " 处，AP " + apN + " 处");
            return list;
        }

        // ---------------- 固定射程加成 ----------------

        private static bool PatchRange(Harmony h)
        {
            var t = AccessTools.TypeByName("WeaponProto+Mode");
            var getRange = t == null ? null : AccessTools.GetDeclaredMethods(t).FirstOrDefault(m => m.Name == "GetRange");
            if (getRange == null) { Log.LogWarning("找不到 WeaponProto.Mode.GetRange"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(RangeTranspiler), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(getRange, transpiler: new HarmonyMethod(pf));
            return true;
        }

        private static IEnumerable<CodeInstruction> RangeTranspiler(IEnumerable<CodeInstruction> input)
        {
            var list = input.ToList();
            int mult = Math.Max(1, RangeBonusMultiplier.Value);
            int curPerk = -1, curSkill = -1, addN = 0, mulN = 0;

            for (int i = 0; i < list.Count; i++)
            {
                if (IsSkillPerkCall(list[i]))
                {
                    var v = ConstValue(list[i - 1]);
                    if (v.HasValue) curSkill = v.Value;
                    continue;
                }
                if (IsPerkCall(list[i]))
                {
                    var v = ConstValue(list[i - 1]);
                    if (v.HasValue) curPerk = v.Value;
                    continue;
                }

                if (mult == 1) continue;

                if (list[i].opcode == OpCodes.Add && i >= 2 && list[i - 2].opcode == OpCodes.Ldloc_0)
                {
                    var v = ConstValue(list[i - 1]);
                    if (v.HasValue && v.Value > 0 &&
                        (curPerk == 184 || curPerk == 203 || curSkill == 26))
                    {
                        SetConst(list[i - 1], v.Value * mult);
                        addN++;
                    }
                    continue;
                }

                if (list[i].opcode == OpCodes.Mul && i >= 2 && list[i - 2].opcode == OpCodes.Ldloc_0 && curPerk == 50)
                {
                    var v = ConstValue(list[i - 1]);
                    if (v.HasValue && v.Value > 1)
                    {
                        SetConst(list[i - 1], 1 + (v.Value - 1) * mult);
                        mulN++;
                    }
                }
            }

            Log.LogInfo("[扫描] 固定射程加成：加法 " + addN + " 处，乘法 " + mulN + " 处（倍率 ×" + mult + "）");
            return list;
        }

        // ---------------- 面板说明数值（全能力） ----------------

        private static bool PatchDescTranspiler(Harmony h)
        {
            var t = AccessTools.TypeByName("SpecTrudogradHUD");
            var getDesc = t == null ? null : AccessTools.Method(t, "GetDesc");
            if (getDesc == null) { Log.LogWarning("找不到 SpecTrudogradHUD.GetDesc"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(DisplayTranspiler), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(getDesc, transpiler: new HarmonyMethod(pf));
            return true;
        }

        private static IEnumerable<CodeInstruction> DisplayTranspiler(IEnumerable<CodeInstruction> input)
        {
            var list = input.ToList();
            int scaled = 0;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!IsMin(list[i])) continue;

                bool usesLevel = false;
                int div = 0;
                for (int j = i - 1; j >= Math.Max(0, i - 10); j--)
                {
                    if (list[j].opcode == OpCodes.Ldloc_0 || list[j].opcode == OpCodes.Ldloc) usesLevel = true;
                    if (list[j].opcode == OpCodes.Div)
                    {
                        var dv = ConstValue(list[j - 1]);
                        if (dv.HasValue) div = dv.Value;
                    }
                }
                if (!usesLevel) continue;

                int step = div >= 3 ? Per3LevelStep.Value
                         : div == 2 ? Per2LevelStep.Value
                         : Per1LevelStep.Value;
                step = Math.Max(1, step);
                if (step == 1) continue;

                list.Insert(i + 1, new CodeInstruction(OpCodes.Ldc_I4, step));
                list.Insert(i + 2, new CodeInstruction(OpCodes.Mul));
                scaled++;
            }

            Log.LogInfo("[扫描] 面板数值公式 " + scaled + " 处");
            return list;
        }

        // ---------------- 能力面板数值同步（枪械学院 / VIP / 深口袋） ----------------

        private static FieldInfo _perkTypeField;

        private static bool PatchDesc(Harmony h)
        {
            var t = AccessTools.TypeByName("SpecTrudogradHUD");
            if (t == null) { Log.LogWarning("找不到 SpecTrudogradHUD"); return false; }

            var getDesc = AccessTools.Method(t, "GetDesc");
            _perkTypeField = AccessTools.Field(t, "_perkType");
            if (getDesc == null || _perkTypeField == null) { Log.LogWarning("找不到 GetDesc"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(DescPostfix), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(getDesc, postfix: new HarmonyMethod(pf));
            return true;
        }

        private static int CurrentLevel()
        {
            try
            {
                var cc = CharacterSelectorHUD.GetCurrent();
                if (cc != null)
                {
                    var ch = cc.Character;
                    if (ch != null && ch.Stats != null) return ch.Stats.Level;
                }
            }
            catch { }
            return 1;
        }

        private static void DescPostfix(object __instance, ref string __result)
        {
            try
            {
                if (__result == null || __instance == null || _perkTypeField == null) return;

                int perk = Convert.ToInt32(_perkTypeField.GetValue(__instance));

                if (perk == 150)
                {
                    int lv = CurrentLevel();
                    int w = lv * Math.Max(1, PocketWeightStep.Value);
                    __result = Regex.Replace(__result, @"负重：\+\s*\d+\s*公斤", "负重：+" + w + "公斤");
                    return;
                }

                if (perk != 229 && perk != 231) return;

                int level = CurrentLevel();
                int value;
                if (perk == 229)
                {
                    int raw = 1 + (level - 1) / 2;
                    if (CraftDamageCap.Value > 0 && raw > CraftDamageCap.Value) raw = CraftDamageCap.Value;
                    value = raw * Math.Max(1, CraftDamageStep.Value);
                }
                else value = Math.Max(0, VipPercent.Value);

                var ms = Regex.Matches(__result, @"\+\s*\d+\s*%");
                if (ms.Count > 0)
                {
                    var m = ms[ms.Count - 1];
                    __result = __result.Substring(0, m.Index) + "+" + value + "%" +
                               __result.Substring(m.Index + m.Length);
                }
            }
            catch (Exception e)
            {
                if (Verbose.Value) Log.LogWarning("[面板] 同步失败：" + e.Message);
            }
        }
    }
}


