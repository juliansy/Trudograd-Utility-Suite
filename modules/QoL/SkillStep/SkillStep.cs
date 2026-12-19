using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SkillStep
{
    [BepInPlugin(Guid, "Skill Step Tweaks", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.julian.skillstep";
        internal static ConfigEntry<int> ShiftClickStep;
        internal static ConfigEntry<bool> IncludeSkills;
        internal static ConfigEntry<bool> IncludeStats;

        private void Awake()
        {
            ShiftClickStep = Config.Bind("Step", "ShiftClickStep", 20,
                "按住 Shift 点击加号/减号时一次增减的数值（默认 20，技能上限 299）。");
            IncludeSkills = Config.Bind("Step", "IncludeSkills", true,
                "是否对技能面板的加减按钮应用自定义 Shift 步进。");
            IncludeStats = Config.Bind("Step", "IncludeStats", false,
                "是否对属性面板的加减按钮应用自定义 Shift 步进（属性上限 11，默认关闭）。");

            var h = new Harmony(Guid);
            int n = 0;
            n += Patch(h, typeof(SkillValueHUD), "Inc", isSkill: true) ? 1 : 0;
            n += Patch(h, typeof(SkillValueHUD), "Dec", isSkill: true) ? 1 : 0;
            n += Patch(h, typeof(StatValueHUD), "Inc", isSkill: false) ? 1 : 0;
            n += Patch(h, typeof(StatValueHUD), "Dec", isSkill: false) ? 1 : 0;
            Logger.LogInfo("Skill Step Tweaks 1.0.0 loaded (hooks=" + n + ", step=" + ShiftClickStep.Value + ")");
        }

        private bool Patch(Harmony h, System.Type type, string method, bool isSkill)
        {
            var original = AccessTools.Method(type, method);
            if (original == null)
            {
                Logger.LogWarning("找不到 " + type.Name + "." + method);
                return false;
            }
            var transpiler = new HarmonyMethod(typeof(Plugin).GetMethod(
                isSkill ? nameof(SkillTranspiler) : nameof(StatTranspiler),
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
            h.Patch(original, transpiler: transpiler);
            return true;
        }

        internal static int GetSkillStep()
        {
            return IncludeSkills.Value ? Mathf.Max(1, ShiftClickStep.Value) : 5;
        }

        internal static int GetStatStep()
        {
            return IncludeStats.Value ? Mathf.Max(1, ShiftClickStep.Value) : 5;
        }

        private static IEnumerable<CodeInstruction> SkillTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceStep(instructions, AccessTools.Method(typeof(Plugin), nameof(GetSkillStep)));
        }

        private static IEnumerable<CodeInstruction> StatTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceStep(instructions, AccessTools.Method(typeof(Plugin), nameof(GetStatStep)));
        }

        private static IEnumerable<CodeInstruction> ReplaceStep(IEnumerable<CodeInstruction> instructions, System.Reflection.MethodInfo getter)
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
                else
                {
                    yield return ins;
                }
            }
        }
    }
}
