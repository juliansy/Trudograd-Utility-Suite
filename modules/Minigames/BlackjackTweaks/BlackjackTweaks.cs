using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System.Linq;

namespace BlackjackTweaks
{
    [BepInPlugin("com.julian.blackjacktweaks", "Blackjack Tweaks", "2.0.1")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<int> PlayerMaxScore;
        internal static ConfigEntry<int> DealerScore;
        internal static ConfigEntry<bool> DealerBelowPlayer;
        internal static ConfigEntry<bool> Verbose;

        private const string KEY_SCORE = "GAMBLING.SCORE";
        private const string KEY_SCORE2 = "GAMBLING.SCORE2";

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            PlayerMaxScore = Config.Bind("Gambling", "PlayerMaxScore", 21,
                "我方点数超过 21 时按该值读取/写入（默认 20）。0 = 不干预。");
            DealerScore = Config.Bind("Gambling", "DealerScore", 0,
                "把对手点数固定成该值（如 12 或 22）。0 = 不干预。优先级高于 DealerBelowPlayer。");
            DealerBelowPlayer = Config.Bind("Gambling", "DealerBelowPlayer", false,
                "读取对手点数时改成「我方点数 - 1」，保证我方点数更大从而获胜。");
            Verbose = Config.Bind("Debug", "Verbose", false, "输出详细日志。");

            int n = 0;
            var h = new Harmony("com.julian.blackjacktweaks");
            n += PatchParseValue(h) ? 1 : 0;
            n += PatchEntityValue(h) ? 1 : 0;
            n += PatchWrite(h) ? 1 : 0;

            Log.LogInfo("Blackjack Tweaks 2.0.1 已加载（我方封顶 " + PlayerMaxScore.Value
                        + "，对手固定 " + DealerScore.Value
                        + "，对手低于我方 " + DealerBelowPlayer.Value + "，挂载 " + n + " 项）");
        }

        // ---------- 数值调整 ----------

        private static int ParseInt(string s)
        {
            int.TryParse(s, out int n);
            return n;
        }

        /// <summary>返回 true 表示需要替换 result</summary>
        private static bool TryAdjust(string key, string raw, Func<int> getPlayerScore, out string result)
        {
            result = null;
            if (string.IsNullOrEmpty(key) || key.IndexOf("GAMBLING", StringComparison.OrdinalIgnoreCase) < 0) return false;
            if (!int.TryParse(raw, out int n)) return false;

            bool isDealer = key.IndexOf("SCORE2", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isDealer)
            {
                if (DealerScore.Value > 0)
                {
                    if (n == DealerScore.Value) return false;
                    result = DealerScore.Value.ToString();
                    if (Verbose.Value) Log.LogInfo("[21点] 对手 " + n + " → " + result);
                    return true;
                }

                if (DealerBelowPlayer.Value)
                {
                    int mine = getPlayerScore();
                    int v = Math.Max(0, mine - 1);
                    if (v == n) return false;
                    result = v.ToString();
                    if (Verbose.Value) Log.LogInfo("[21点] 对手 " + n + " → " + result + "（我方 " + mine + "）");
                    return true;
                }
                return false;
            }

            if (PlayerMaxScore.Value <= 0 || n <= 21) return false;
            result = PlayerMaxScore.Value.ToString();
            if (Verbose.Value) Log.LogInfo("[21点] 我方 " + n + " → " + result);
            return true;
        }

        // ---------- GameUtils.ParseValue ----------

        private static bool PatchParseValue(Harmony h)
        {
            var t = AccessTools.TypeByName("GameUtils");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "ParseValue" && x.GetParameters().Length == 2);
            if (m == null) { Log.LogWarning("找不到 GameUtils.ParseValue"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(ParseValuePostfix), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            h.Patch(m, postfix: new HarmonyMethod(pf));
            return true;
        }

        private static void ParseValuePostfix(object[] __args, ref string __result)
        {
            try
            {
                var expr = __args != null && __args.Length > 1 ? __args[1] as string : null;
                if (string.IsNullOrEmpty(expr)) return;
                if (expr.IndexOf("GAMBLING", StringComparison.OrdinalIgnoreCase) < 0) return;

                var ec = __args[0] as EntityComponent;
                if (TryAdjust(expr, __result, () => ReadScore(ec), out var v)) __result = v;
            }
            catch { }
        }

        // ---------- Entity.GetValue / GetValueOrZero ----------

        private static bool PatchEntityValue(Harmony h)
        {
            var t = AccessTools.TypeByName("Entity");
            if (t == null) { Log.LogWarning("找不到 Entity"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(EntityValuePostfix), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            int n = 0;
            foreach (var name in new[] { "GetValue", "GetValueOrZero" })
            {
                var m = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == name && x.GetParameters().Length == 1);
                if (m == null) continue;
                h.Patch(m, postfix: new HarmonyMethod(pf));
                n++;
            }
            return n > 0;
        }

        private static void EntityValuePostfix(object __instance, object[] __args, ref string __result)
        {
            try
            {
                var key = __args != null && __args.Length > 0 ? __args[0] as string : null;
                var e = __instance as Entity;
                if (TryAdjust(key, __result, () => ReadScore(e), out var v)) __result = v;
            }
            catch { }
        }

        // ---------- 写入侧兜底 ----------

        private static bool PatchWrite(Harmony h)
        {
            var t = AccessTools.TypeByName("Entity");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "AddKeyValue" && x.GetParameters().Length == 2);
            if (m == null) { Log.LogWarning("找不到 Entity.AddKeyValue"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(WritePrefix), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static void WritePrefix(object __instance, object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2) return;
                var e = __instance as Entity;
                if (TryAdjust(__args[0] as string, __args[1] as string, () => ReadScore(e), out var v)) __args[1] = v;
            }
            catch { }
        }

        // ---------- 读取我方点数（跳过自己的补丁，直接取原值） ----------

        private static int ReadScore(Entity e)
        {
            try { if (e != null) return ParseInt(e.GetValue(KEY_SCORE)); } catch { }
            return 0;
        }

        private static int ReadScore(EntityComponent ec)
        {
            try { if (ec != null) return ReadScore(ec.Entity); } catch { }
            return 0;
        }
    }
}

