using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine.UI;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    /// <summary>Removes the trailing full stop from ruble price labels.</summary>
    public sealed class CurrencyDisplayModule : SuiteModule
    {
        public override string Section => "Interface.CurrencyDisplay";
        public override string DisplayName => "货币文本格式";

        internal static ConfigEntry<bool> TrimTrailingPeriod;
        internal static bool LoggedOnce;

        public override void BindOptions(ConfigFile config)
        {
            TrimTrailingPeriod = config.Bind(Section, "TrimTrailingPeriod", true,
                "去除价格文本末尾的“。”（例如“卢布。”改为“卢布”）。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            h.CreateClassProcessor(typeof(CurrencyDisplayLocalizePatch)).Patch();
            h.CreateClassProcessor(typeof(CurrencyDisplaySlotPatch)).Patch();
            SuitePlugin.Log.LogInfo("[Interface.CurrencyDisplay] 已挂载货币文本补丁");
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
        }

        internal static void TrimText(Text text)
        {
            if (!TrimTrailingPeriod.Value) return;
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
                    SuitePlugin.Log.LogInfo("[Interface.CurrencyDisplay] 已去除货币文本末尾句号");
                }
            }
        }
    }

    [HarmonyPatch]
    internal static class CurrencyDisplayLocalizePatch
    {
        private const string Key = "bartermenu.currency";

        private static void TrimPeriod(string key, ref string __result)
        {
            if (!CurrencyDisplayModule.TrimTrailingPeriod.Value) return;
            if (key == Key && __result != null && __result.Contains("卢布。"))
                __result = __result.Replace("卢布。", "卢布");
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Localization), "Localize", new[] { typeof(string) })]
        private static void PostfixLocalize(string __0, ref string __result) => TrimPeriod(__0, ref __result);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Localization), "LocalizeKey", new[] { typeof(string) })]
        private static void PostfixLocalizeKey(string __0, ref string __result) => TrimPeriod(__0, ref __result);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Localization), "LoadStrings", new[] { typeof(string) })]
        private static void PostfixLoadStrings()
        {
            if (!CurrencyDisplayModule.TrimTrailingPeriod.Value) return;
            try
            {
                var db = Traverse.Create(typeof(Localization)).Field("m_DataBase").GetValue<Dictionary<string, string>>();
                if (db != null && db.TryGetValue(Key, out string v) && v != null && v.Contains("卢布。"))
                    db[Key] = v.Replace("卢布。", "卢布");
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogDebug("[Interface.CurrencyDisplay] LoadStrings 修改失败: " + e.Message);
            }
        }
    }

    [HarmonyPatch]
    internal static class CurrencyDisplaySlotPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(InventorySlot), "SetCost", new[] { typeof(int) })]
        private static void PostfixSetCost(InventorySlot __instance) => CurrencyDisplayModule.TrimText(__instance.CostText);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BarterHUD), "InvalidateCostText", new[] { typeof(Text), typeof(int) })]
        private static void PostfixInvalidateCostText(Text __0) => CurrencyDisplayModule.TrimText(__0);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CostTextLocalized), "Start")]
        private static void PostfixCostTextLocalizedStart(CostTextLocalized __instance)
        {
            try { CurrencyDisplayModule.TrimText(__instance.GetComponent<Text>()); }
            catch (Exception e) { SuitePlugin.Log.LogDebug("[Interface.CurrencyDisplay] CostTextLocalized 失败: " + e.Message); }
        }
    }
}
