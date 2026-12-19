using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using UnityEngine.UI;

namespace NoRublePeriod
{
    [BepInPlugin(Guid, "No Ruble Period", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.julian.norubleperiod";
        internal static BepInEx.Logging.ManualLogSource LoggerStatic;
        internal static bool LoggedOnce;

        private void Awake()
        {
            LoggerStatic = Logger;
            var h = new Harmony(Guid);
            // 合并 DLL 时只处理本模块命名空间内的补丁类，避免把其它模块的补丁重复挂载。
            foreach (var t in GetType().Assembly.GetTypes())
            {
                if (t.Namespace == typeof(Plugin).Namespace)
                    h.CreateClassProcessor(t).Patch();
            }
            int n = 0;
            foreach (var m in h.GetPatchedMethods())
            {
                n++;
                Logger.LogInfo("[No Ruble Period] 已挂载: " + m.DeclaringType?.FullName + "." + m.Name);
            }
            Logger.LogInfo("[No Ruble Period] 1.0.0 已加载（去除货币文本末尾句号），补丁数 " + n);
        }

        internal static void TrimText(Text text)
        {
            if (text == null) return;
            string s = text.text;
            if (string.IsNullOrEmpty(s)) return;
            string t = s.Replace("卢布。", "卢布").TrimEnd('。', ' ');
            if (t != s)
            {
                text.text = t;
                if (!LoggedOnce)
                {
                    LoggedOnce = true;
                    LoggerStatic?.LogInfo("[No Ruble Period] 已去除货币文本末尾句号");
                }
            }
        }
    }

    [HarmonyPatch]
    internal static class LocalizePatch
    {
        private const string Key = "bartermenu.currency";

        private static void TrimPeriod(string key, ref string __result)
        {
            if (key == Key && __result != null && __result.Contains("卢布。"))
            {
                __result = __result.Replace("卢布。", "卢布");
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Localization), "Localize", new[] { typeof(string) })]
        private static void PostfixLocalize(string __0, ref string __result)
        {
            TrimPeriod(__0, ref __result);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Localization), "LocalizeKey", new[] { typeof(string) })]
        private static void PostfixLocalizeKey(string __0, ref string __result)
        {
            TrimPeriod(__0, ref __result);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Localization), "LoadStrings", new[] { typeof(string) })]
        private static void PostfixLoadStrings()
        {
            try
            {
                var db = Traverse.Create(typeof(Localization)).Field("m_DataBase").GetValue<Dictionary<string, string>>();
                if (db != null && db.TryGetValue(Key, out string v) && v != null && v.Contains("卢布。"))
                {
                    db[Key] = v.Replace("卢布。", "卢布");
                    Plugin.LoggerStatic?.LogInfo("[No Ruble Period] 已修改 Localization.m_DataBase 中的货币文本");
                }
            }
            catch (Exception ex)
            {
                Plugin.LoggerStatic?.LogDebug("[No Ruble Period] LoadStrings 修改失败: " + ex.Message);
            }
        }
    }

    [HarmonyPatch]
    internal static class SlotTextPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(InventorySlot), "SetCost", new[] { typeof(int) })]
        private static void PostfixSetCost(InventorySlot __instance)
        {
            Plugin.TrimText(__instance.CostText);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BarterHUD), "InvalidateCostText", new[] { typeof(Text), typeof(int) })]
        private static void PostfixInvalidateCostText(Text __0)
        {
            Plugin.TrimText(__0);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CostTextLocalized), "Start")]
        private static void PostfixCostTextLocalizedStart(CostTextLocalized __instance)
        {
            try
            {
                Plugin.TrimText(__instance.GetComponent<Text>());
            }
            catch (Exception ex)
            {
                Plugin.LoggerStatic?.LogDebug("[No Ruble Period] CostTextLocalized 失败: " + ex.Message);
            }
        }
    }
}
