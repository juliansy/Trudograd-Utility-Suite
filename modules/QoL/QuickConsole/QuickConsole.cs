using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace QuickConsole
{
    [BepInPlugin(Guid, "Quick Console", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.julian.quickconsole";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<KeyCode> ConsoleKey;
        internal static ConfigEntry<KeyCode> ConsoleModifier;
        internal static ConfigEntry<bool> SkipPassword;
        internal static ConfigEntry<bool> Verbose;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            ConsoleKey = Config.Bind("Keys", "ConsoleKey", KeyCode.F10,
                "打开/关闭游戏控制台的按键（默认 F10；None 关闭）。");
            ConsoleModifier = Config.Bind("Keys", "ConsoleModifier", KeyCode.LeftControl,
                "打开控制台时要同时按住的修饰键（默认 LeftControl；要单键则设 None）。");
            SkipPassword = Config.Bind("General", "SkipPassword", true,
                "跳过控制台口令（不用再输 youshallnotpass）。");
            Verbose = Config.Bind("Debug", "Verbose", false, "输出调试日志。");

            try
            {
            // 合并 DLL 时只处理本模块命名空间内的补丁类。
            var h = new Harmony(Guid);
            foreach (var t in typeof(Plugin).Assembly.GetTypes())
            {
                if (t.Namespace == typeof(Plugin).Namespace)
                    h.CreateClassProcessor(t).Patch();
            }
                Log.LogInfo("Quick Console " + Version + " loaded");
            }
            catch (Exception e)
            {
                Log.LogError("patch failed: " + e);
            }
        }

        private void Update()
        {
            if (ConsoleKey.Value == KeyCode.None) return;
            if (ConsoleModifier.Value != KeyCode.None && !Input.GetKey(ConsoleModifier.Value)) return;
            if (!Input.GetKeyDown(ConsoleKey.Value)) return;

            try
            {
                if (Game.World == null) return;
                var m = AccessTools.Method(typeof(Game), "ToggleConsole")
                        ?? AccessTools.Method(typeof(global::Console), "Toggle");
                if (m != null) m.Invoke(Game.World, null);
            }
            catch (Exception e)
            {
                if (Verbose.Value) Log.LogWarning("toggle console failed: " + e.Message);
            }
        }
    }

    // 打开控制台时自动解锁口令
    [HarmonyPatch(typeof(global::Console), "Toggle")]
    internal static class PatchConsoleToggle
    {
        private static void Postfix(global::Console __instance)
        {
            if (!Plugin.SkipPassword.Value) return;
            try
            {
                if (__instance.IsActive)
                    AccessTools.Field(typeof(global::Console), "youShallNotPass")?.SetValue(__instance, false);
            }
            catch (Exception e) { if (Plugin.Verbose.Value) Plugin.Log.LogWarning("unlock failed: " + e.Message); }
        }
    }

    // 双保险：任何命令执行前都解锁
    [HarmonyPatch(typeof(global::Console), "ExecuteCommand")]
    internal static class PatchExecuteCommand
    {
        private static void Prefix(global::Console __instance)
        {
            if (!Plugin.SkipPassword.Value) return;
            try
            {
                AccessTools.Field(typeof(global::Console), "youShallNotPass")?.SetValue(__instance, false);
            }
            catch { }
        }
    }
}
