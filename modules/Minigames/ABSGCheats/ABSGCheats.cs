using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using ABSGHUD = ABSG.ABSGHUD;

namespace ABSGCheats
{
    [BepInPlugin(GUID, "Sea Battle Tweaks", "1.4.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "com.julian.absgcheats";

        public static ConfigEntry<float> TorpedoSpeed;
        public static ConfigEntry<float> FireInterval;
        public static ConfigEntry<float> ShipSpeed;
        public static ConfigEntry<bool> Verbose;

        internal static BepInEx.Logging.ManualLogSource Log;

        void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            TorpedoSpeed = Config.Bind("General", "TorpedoSpeed", 2.0f,
                "鱼雷推进速度倍率（对应 TraectoryHUD.StepDelay ÷ N）。1 = 原版，2 = 快一倍。");

            FireInterval = Config.Bind("General", "FireInterval", 2.0f,
                "发射间隔缩短倍率（爆炸动画时长 ÷ N，动画结束才能再发射）。1 = 原版。");

            ShipSpeed = Config.Bind("General", "ShipSpeed", 1.0f,
                "敌船（船链）速度倍率。1 = 原版，0.5 = 慢一半，大于 1 会变快。");

            Verbose = Config.Bind("General", "Verbose", false,
                "输出详细日志，排查问题时改为 true。");

            try
            {
                var h = new Harmony(GUID);
                var mi = AccessTools.Method(typeof(ABSGHUD), "Start");
                if (mi == null)
                {
                    Log.LogWarning("找不到方法 ABSGHUD.Start");
                    return;
                }

                h.Patch(mi, postfix: new HarmonyMethod(
                    typeof(Plugin).GetMethod(nameof(StartPostfix), BindingFlags.Static | BindingFlags.NonPublic)));

                Log.LogInfo("Sea Battle Tweaks 1.4.0 已加载（鱼雷速度 ×" + TorpedoSpeed.Value
                            + "，发射间隔 ÷" + FireInterval.Value
                            + "，船速 ×" + ShipSpeed.Value + "，挂载 1/1）。");
            }
            catch (Exception e)
            {
                Log.LogError("初始化失败：" + e);
            }
        }

        // ---------- 组件字段 ----------
        private static readonly FieldInfo ChainField = AccessTools.Field(typeof(ABSGHUD), "Chain");
        private static readonly FieldInfo TrajectoryField = AccessTools.Field(typeof(ABSGHUD), "TrajectoryHUD");
        private static readonly FieldInfo ExplosionField = AccessTools.Field(typeof(ABSGHUD), "Explosion");

        private static readonly FieldInfo ChainSpeedField = F("ABSG.ABSGChainHUD", "Speed");
        private static readonly FieldInfo StepDelayField = F("ABSG.ABSGTraectoryHUD", "StepDelay");
        private static readonly FieldInfo ExplosionTimeField = F("ABSG.ABSGExplosionHUD", "ExplosionTime");

        private static FieldInfo F(string typeName, string fieldName)
        {
            try
            {
                var t = AccessTools.TypeByName(typeName);
                return t == null ? null : AccessTools.Field(t, fieldName);
            }
            catch { return null; }
        }

        private static void Scale(ABSGHUD hud, FieldInfo holderField, FieldInfo valueField, float factor)
        {
            if (holderField == null || valueField == null) return;

            var holder = holderField.GetValue(hud);
            if (holder == null) return;

            if (valueField.GetValue(holder) is float f && f > 0f)
                valueField.SetValue(holder, f * factor);
        }

        private static void StartPostfix(ABSGHUD __instance)
        {
            if (__instance == null) return;

            try
            {
                float speed = TorpedoSpeed.Value;
                if (speed > 0f && Math.Abs(speed - 1f) > 0.001f)
                    Scale(__instance, TrajectoryField, StepDelayField, 1f / speed);

                float interval = FireInterval.Value;
                if (interval > 0f && Math.Abs(interval - 1f) > 0.001f)
                    Scale(__instance, ExplosionField, ExplosionTimeField, 1f / interval);

                float ship = ShipSpeed.Value;
                if (ship > 0f && Math.Abs(ship - 1f) > 0.001f)
                    Scale(__instance, ChainField, ChainSpeedField, ship);

                if (Verbose.Value)
                    Log.LogInfo("[速度] 鱼雷 ×" + speed + "，发射间隔 ÷" + interval + "，船速 ×" + ship + " 已应用");
            }
            catch (Exception e)
            {
                Log.LogWarning("[速度] 应用失败：" + e.GetType().Name + " " + e.Message);
            }
        }
    }
}
