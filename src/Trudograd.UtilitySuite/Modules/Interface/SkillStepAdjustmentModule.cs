using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    /// <summary>Shift-click +/- increments on skill and attribute panels use a configurable step.</summary>
    public sealed class SkillStepAdjustmentModule : SuiteModule
    {
        public override string Section => "Interface.SkillStepAdjustment";
        public override string DisplayName => "技能/属性步进调整";

        internal static ConfigEntry<int> ShiftClickStep;
        internal static ConfigEntry<bool> IncludeSkills;
        internal static ConfigEntry<bool> IncludeStats;

        public override void BindOptions(ConfigFile config)
        {
            ShiftClickStep = config.Bind(Section, "ShiftClickStep", 20,
                "按住 Shift 点击加号/减号时一次增减的数值（默认 20，技能上限 299）。");
            IncludeSkills = config.Bind(Section, "IncludeSkills", true,
                "是否对技能面板的加减按钮应用自定义 Shift 步进。");
            IncludeStats = config.Bind(Section, "IncludeStats", false,
                "是否对属性面板的加减按钮应用自定义 Shift 步进（属性上限 11，默认关闭）。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            int n = 0;
            n += Patch(h, typeof(SkillValueHUD), "Inc", true) ? 1 : 0;
            n += Patch(h, typeof(SkillValueHUD), "Dec", true) ? 1 : 0;
            n += Patch(h, typeof(StatValueHUD), "Inc", false) ? 1 : 0;
            n += Patch(h, typeof(StatValueHUD), "Dec", false) ? 1 : 0;
            SuitePlugin.Log.LogInfo("[Interface.SkillStepAdjustment] hooks=" + n + ", step=" + ShiftClickStep.Value);
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
        }

        private bool Patch(Harmony h, System.Type type, string method, bool isSkill)
        {
            var original = AccessTools.Method(type, method);
            if (original == null)
            {
                SuitePlugin.Log.LogWarning("[Interface.SkillStepAdjustment] 找不到 " + type.Name + "." + method);
                return false;
            }
            var transpiler = new HarmonyMethod(typeof(SkillStepAdjustmentModule).GetMethod(
                isSkill ? nameof(SkillTranspiler) : nameof(StatTranspiler),
                BindingFlags.Static | BindingFlags.NonPublic));
            h.Patch(original, transpiler: transpiler);
            return true;
        }

        internal static int GetSkillStep() => IncludeSkills.Value ? Mathf.Max(1, ShiftClickStep.Value) : 5;
        internal static int GetStatStep() => IncludeStats.Value ? Mathf.Max(1, ShiftClickStep.Value) : 5;

        private static IEnumerable<CodeInstruction> SkillTranspiler(IEnumerable<CodeInstruction> instructions) =>
            ReplaceStep(instructions, AccessTools.Method(typeof(SkillStepAdjustmentModule), nameof(GetSkillStep)));

        private static IEnumerable<CodeInstruction> StatTranspiler(IEnumerable<CodeInstruction> instructions) =>
            ReplaceStep(instructions, AccessTools.Method(typeof(SkillStepAdjustmentModule), nameof(GetStatStep)));

        private static IEnumerable<CodeInstruction> ReplaceStep(IEnumerable<CodeInstruction> instructions, MethodInfo getter)
        {
            foreach (var ins in instructions)
            {
                if (ins.opcode == System.Reflection.Emit.OpCodes.Ldc_I4_5)
                {
                    var replacement = new CodeInstruction(System.Reflection.Emit.OpCodes.Call, getter);
                    replacement.labels.AddRange(ins.labels);
                    replacement.blocks.AddRange(ins.blocks);
                    yield return replacement;
                }
                else yield return ins;
            }
        }
    }
}
