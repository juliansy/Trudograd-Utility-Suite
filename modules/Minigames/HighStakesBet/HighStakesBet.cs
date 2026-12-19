using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using ABBG;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace HighStakesBet
{
    [BepInPlugin(GUID, "High Stakes Bet", "1.5.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "com.julian.highstakesbet";

        public static ConfigEntry<string> BetMap;
        public static ConfigEntry<int> Multiplier;
        public static ConfigEntry<bool> Verbose;

        internal static BepInEx.Logging.ManualLogSource Log;

        void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            BetMap = Config.Bind("General", "BetMap", "0=20,5=100,10=500,15=2000,20=10000",
                "下注额映射，格式 原值=新值，多个用英文逗号分隔。留空则使用 Multiplier。");
            Multiplier = Config.Bind("General", "Multiplier", 10,
                "倍数：当 BetMap 没有匹配到原值时，新下注额 = 原值 × 该倍数。");
            Verbose = Config.Bind("General", "Verbose", false,
                "输出详细日志。排查问题时改为 true。");

            try
            {
                Patches.Install(new Harmony(GUID));
                Log.LogInfo("High Stakes Bet 1.5.0 已加载（下注档位已替换）。");
            }
            catch (Exception e)
            {
                Log.LogError("初始化失败：" + e);
            }
        }

        public static int MapBet(int orig)
        {
            string s = BetMap.Value;
            if (!string.IsNullOrEmpty(s))
            {
                foreach (var kv in s.Split(','))
                {
                    var p = kv.Split('=');
                    if (p.Length != 2) continue;
                    int a, b;
                    if (int.TryParse(p[0].Trim(), out a) && int.TryParse(p[1].Trim(), out b) && a == orig)
                        return b;
                }
            }
            return orig <= 0 ? orig : orig * Multiplier.Value;
        }
    }

    internal static class Patches
    {
        private static readonly FieldInfo LocField =
            typeof(LocalizedText).GetField("_locText",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private static readonly Regex BetKey =
            new Regex(@"^abbg\.mainmenu\.(\d+)rub$", RegexOptions.IgnoreCase);

        public static void Install(Harmony h)
        {
            TryPatch(h, typeof(ABBGBetButtonHUD), "Init", nameof(BetInit));
            TryPatch(h, typeof(LocalizedText), "UpdateText", nameof(TextLocalized));
            TryPatch(h, typeof(LocalizedStyleText), "UpdateText", nameof(TextStyleLocalized));
        }

        private static void TryPatch(Harmony h, Type type, string method, string postfixName)
        {
            try
            {
                var mi = AccessTools.Method(type, method);
                if (mi == null)
                {
                    Plugin.Log.LogWarning("找不到方法 " + type.Name + "." + method);
                    return;
                }
                var pi = typeof(Patches).GetMethod(postfixName,
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                h.Patch(mi, postfix: new HarmonyMethod(pi));
                if (Plugin.Verbose.Value) Plugin.Log.LogInfo("已挂钩 " + type.Name + "." + method);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("挂钩 " + type.Name + "." + method + " 失败：" + e);
            }
        }

        // ---------- 按钮 Bet 字段 ----------
        private static readonly Dictionary<int, int> OrigBet = new Dictionary<int, int>();

        private static void BetInit(ABBGBetButtonHUD __instance)
        {
            int id = __instance.GetInstanceID();
            int baseBet;
            if (!OrigBet.TryGetValue(id, out baseBet))
            {
                baseBet = __instance.Bet;
                OrigBet[id] = baseBet;
            }
            int nb = Plugin.MapBet(baseBet);
            __instance.Bet = nb;
            if (Plugin.Verbose.Value)
                Plugin.Log.LogInfo(string.Format("[下注] {0} {1} -> {2}", __instance.name, baseBet, nb));
        }

        // ---------- 界面文字 ----------
        private static void TextLocalized(LocalizedText __instance) => Handle(__instance, "LocalizedText");
        private static void TextStyleLocalized(LocalizedStyleText __instance) => Handle(__instance, "LocalizedStyleText");

        private static void Handle(LocalizedText inst, string who)
        {
            if (LocField == null) return;
            string key = LocField.GetValue(inst) as string;
            if (string.IsNullOrEmpty(key)) return;

            var m = BetKey.Match(key);
            if (!m.Success)
            {
                if (Plugin.Verbose.Value && key.Contains("rub"))
                    Plugin.Log.LogInfo(string.Format("[文字·跳过] {0} key='{1}'", who, key));
                return;
            }

            int oldBet = int.Parse(m.Groups[1].Value);
            int newBet = Plugin.MapBet(oldBet);

            var txt = inst.GetComponent<Text>();
            if (txt == null || string.IsNullOrEmpty(txt.text)) return;

            string updated = txt.text.Replace(m.Groups[1].Value, newBet.ToString());
            if (updated != txt.text)
            {
                txt.text = updated;
                if (Plugin.Verbose.Value)
                    Plugin.Log.LogInfo(string.Format("[文字] key='{0}'  {1}  ->  {2}", key, txt.text, updated));
            }
        }
    }
}
