using System;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    /// <summary>Opens/toggles the game console with a configurable hotkey and optional password skip.</summary>
    public sealed class ConsoleShortcutModule : SuiteModule
    {
        public override string Section => "Interface.ConsoleShortcut";
        public override string DisplayName => "开发者控制台快捷键";

        internal static ConfigEntry<KeyCode> ToggleKey;
        internal static ConfigEntry<KeyCode> ToggleModifier;
        internal static ConfigEntry<bool> SkipPasswordEnabled;

        public override void BindOptions(ConfigFile config)
        {
            ToggleKey = config.Bind(Section, "ConsoleKey", KeyCode.F10,
                "打开/关闭游戏控制台的按键（默认 F10；None 关闭）。");
            ToggleModifier = config.Bind(Section, "ConsoleModifier", KeyCode.LeftControl,
                "打开控制台时要同时按住的修饰键（默认 LeftControl；要单键则设 None）。");
            SkipPasswordEnabled = config.Bind(Section, "SkipPassword", true,
                "跳过控制台口令（不用再输 youshallnotpass）。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            h.CreateClassProcessor(typeof(ConsoleShortcutTogglePatch)).Patch();
            h.CreateClassProcessor(typeof(ConsoleShortcutCommandPatch)).Patch();
            SuitePlugin.Log.LogInfo("[Interface.ConsoleShortcut] loaded");
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
        }

        public override void OnUpdate()
        {
            if (ToggleKey.Value == KeyCode.None) return;
            if (ToggleModifier.Value != KeyCode.None && !Input.GetKey(ToggleModifier.Value)) return;
            if (!Input.GetKeyDown(ToggleKey.Value)) return;

            try
            {
                if (Game.World == null) return;
                var m = AccessTools.Method(typeof(Game), "ToggleConsole")
                        ?? AccessTools.Method(typeof(global::Console), "Toggle");
                m?.Invoke(Game.World, null);
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[Interface.ConsoleShortcut] toggle console failed: " + e.Message);
            }
        }
    }

    [HarmonyPatch(typeof(global::Console), "Toggle")]
    internal static class ConsoleShortcutTogglePatch
    {
        private static void Postfix(global::Console __instance)
        {
            if (!ConsoleShortcutModule.SkipPasswordEnabled.Value) return;
            try
            {
                if (__instance.IsActive)
                    AccessTools.Field(typeof(global::Console), "youShallNotPass")?.SetValue(__instance, false);
            }
            catch (Exception e) { SuitePlugin.Log.LogDebug("[Interface.ConsoleShortcut] unlock failed: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(global::Console), "ExecuteCommand")]
    internal static class ConsoleShortcutCommandPatch
    {
        private static void Prefix(global::Console __instance)
        {
            if (!ConsoleShortcutModule.SkipPasswordEnabled.Value) return;
            try { AccessTools.Field(typeof(global::Console), "youShallNotPass")?.SetValue(__instance, false); }
            catch { }
        }
    }
}
