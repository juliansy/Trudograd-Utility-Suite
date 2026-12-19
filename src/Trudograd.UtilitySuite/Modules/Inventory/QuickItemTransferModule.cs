using System;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Trudograd.UtilitySuite.Modules.InventorySystem
{
    /// <summary>Configurable modified-click shortcuts for moving items between inventories.</summary>
    public sealed class QuickItemTransferModule : SuiteModule
    {
        public override string Section => "Inventory.QuickItemTransfer";
        public override string DisplayName => "物品快捷移动";

        internal static ConfigEntry<KeyCode> PrimaryMoveModifier;
        internal static ConfigEntry<int> PrimaryMoveCount;
        internal static ConfigEntry<KeyCode> SecondaryMoveModifier;
        internal static ConfigEntry<int> SecondaryMoveCount;
        internal static ConfigEntry<KeyCode> StackMoveModifier;
        internal static ConfigEntry<bool> PlainLeftClickMovesPrimary;
        internal static ConfigEntry<bool> AllowOnEquipmentSlots;
        internal static ConfigEntry<bool> AllowInCraftingSlots;
        internal static ConfigEntry<float> ClickSuppressSeconds;
        internal static ConfigEntry<bool> VerboseLogging;

        private static MethodInfo _doConsoleAction;
        private static PropertyInfo _itemProp;
        private static int _pending; // 0 none (-1 all, >0 count)
        private static bool _suppress;
        private static float _suppressUntil;
        private static bool _inMove;
        private static int _lastDownFrame = -1;
        private static object _lastDownSlot;

        public override void BindOptions(ConfigFile config)
        {
            PrimaryMoveModifier = config.Bind(Section, "PrimaryMoveModifier", KeyCode.LeftControl,
                "主快捷移动修饰键（默认 LeftControl）。None 可关闭主快捷移动。");
            PrimaryMoveCount = config.Bind(Section, "PrimaryMoveCount", 1,
                new ConfigDescription("主快捷移动一次移动的数量（默认 1）。", new AcceptableValueRange<int>(1, 9999)));
            SecondaryMoveModifier = config.Bind(Section, "SecondaryMoveModifier", KeyCode.RightControl,
                "次快捷移动修饰键（默认 RightControl）。None 可关闭次快捷移动。");
            SecondaryMoveCount = config.Bind(Section, "SecondaryMoveCount", 5,
                new ConfigDescription("次快捷移动一次移动的数量（默认 5）。", new AcceptableValueRange<int>(1, 9999)));
            StackMoveModifier = config.Bind(Section, "StackMoveModifier", KeyCode.LeftShift,
                "整叠移动修饰键（默认 LeftShift）。None 可关闭。");
            PlainLeftClickMovesPrimary = config.Bind(Section, "PlainLeftClickMovesPrimary", false,
                "普通左键单击是否也按主数量移动（会牺牲原版拖拽手感）。");
            AllowOnEquipmentSlots = config.Bind(Section, "AllowOnEquipmentSlots", false,
                "是否允许在装备槽上使用快捷移动。");
            AllowInCraftingSlots = config.Bind(Section, "AllowInCraftingSlots", false,
                "是否允许在制作界面材料槽上使用快捷移动。");
            ClickSuppressSeconds = config.Bind(Section, "ClickSuppressSeconds", 0.4f,
                new ConfigDescription("快捷移动后继续吞掉后续点击事件的时间（秒）。", new AcceptableValueRange<float>(0.1f, 2f)));
            VerboseLogging = config.Bind(Section, "VerboseLogging", false, "输出模块调试日志。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            int n = 0;
            n += PatchSlot(h) ? 1 : 0;
            n += PatchMovePanel(h) ? 1 : 0;
            SuitePlugin.Log.LogInfo("[Inventory.QuickItemTransfer] hooks=" + n
                + ", primary=" + PrimaryMoveModifier.Value + " x" + PrimaryMoveCount.Value
                + ", secondary=" + SecondaryMoveModifier.Value + " x" + SecondaryMoveCount.Value);
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
            _pending = 0;
            _inMove = false;
            _suppress = false;
        }

        private static bool PatchSlot(Harmony h)
        {
            var t = AccessTools.TypeByName("InventorySlot");
            if (t == null) { SuitePlugin.Log.LogWarning("[Inventory.QuickItemTransfer] InventorySlot not found"); return false; }
            _itemProp = AccessTools.Property(t, "Item");
            var pfDown = typeof(QuickItemTransferModule).GetMethod(nameof(BeforePointerDown), BindingFlags.Static | BindingFlags.NonPublic);
            var pfUp = typeof(QuickItemTransferModule).GetMethod(nameof(BeforePointerUp), BindingFlags.Static | BindingFlags.NonPublic);
            var pfClick = typeof(QuickItemTransferModule).GetMethod(nameof(BeforeClick), BindingFlags.Static | BindingFlags.NonPublic);
            int n = 0;
            var mDown = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "OnPointerDown");
            if (mDown != null) { h.Patch(mDown, prefix: new HarmonyMethod(pfDown)); n++; }
            var mUp = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "OnPointerUp");
            if (mUp != null) { h.Patch(mUp, prefix: new HarmonyMethod(pfUp)); n++; }
            var mClick = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "OnPointerClick");
            if (mClick != null) { h.Patch(mClick, prefix: new HarmonyMethod(pfClick)); n++; }
            return n > 0;
        }

        private static bool BeforePointerDown(object __instance, BaseEventData e)
        {
            if (_lastDownFrame == Time.frameCount && ReferenceEquals(_lastDownSlot, __instance))
            {
                _suppress = true;
                if (VerboseLogging.Value) SuitePlugin.Log.LogInfo("[Inventory.QuickItemTransfer] duplicate down ignored");
                return false;
            }
            _lastDownFrame = Time.frameCount;
            _lastDownSlot = __instance;
            _suppress = false;
            _suppressUntil = 0f;
            try
            {
                if (__instance == null) return true;
                var item = _itemProp?.GetValue(__instance, null) as Item;
                if (item == null || item.Count <= 0) return true;
                var ped = e as PointerEventData;
                if (ped == null) return true;
                if (!AllowOnEquipmentSlots.Value && IsEquipmentLocation(__instance)) return true;
                if (!AllowInCraftingSlots.Value && IsCraftingLocation(__instance)) return true;

                bool primary = IsDown(PrimaryMoveModifier.Value);
                bool secondary = IsDown(SecondaryMoveModifier.Value);
                bool stack = IsDown(StackMoveModifier.Value);

                if (ped.button == PointerEventData.InputButton.Right)
                {
                    if (SecondaryMoveModifier.Value != KeyCode.None && secondary)
                    {
                        Move(__instance, Math.Min(SecondaryMoveCount.Value, item.Count));
                        _suppress = true;
                        return false;
                    }
                    return true;
                }
                if (ped.button != PointerEventData.InputButton.Left) return true;
                if (StackMoveModifier.Value != KeyCode.None && stack)
                {
                    Move(__instance, -1);
                    _suppress = true;
                    return false;
                }
                if ((PrimaryMoveModifier.Value != KeyCode.None && primary) || PlainLeftClickMovesPrimary.Value)
                {
                    Move(__instance, Math.Min(PrimaryMoveCount.Value, item.Count));
                    _suppress = true;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                if (VerboseLogging.Value) SuitePlugin.Log.LogWarning("[Inventory.QuickItemTransfer] down: " + ex.Message);
                return true;
            }
        }

        private static bool BeforePointerUp(object __instance, BaseEventData e)
        {
            if (!_suppress) return true;
            _suppressUntil = Time.unscaledTime + Mathf.Max(0.1f, ClickSuppressSeconds.Value);
            return false;
        }

        private static bool BeforeClick(object __instance, BaseEventData e)
        {
            if (_suppress || Time.unscaledTime <= _suppressUntil)
            {
                _suppress = false;
                _suppressUntil = 0f;
                return false;
            }
            return true;
        }

        private static bool IsDown(KeyCode key)
        {
            if (key == KeyCode.None) return false;
            return Input.GetKey(key);
        }

        private static bool IsEquipmentLocation(object slot)
        {
            try
            {
                var p = AccessTools.Property(slot.GetType(), "Location");
                if (p == null) return false;
                int loc = Convert.ToInt32(p.GetValue(slot, null));
                return loc == 1 || loc == 2 || loc == 5 || loc == 9 || loc == 15 || loc == 16 || (loc >= 17 && loc <= 22);
            }
            catch { return false; }
        }

        private static bool IsCraftingLocation(object slot)
        {
            try
            {
                var p = AccessTools.Property(slot.GetType(), "Location");
                if (p == null) return false;
                int loc = Convert.ToInt32(p.GetValue(slot, null));
                return (loc >= 10 && loc <= 14) || loc == 23 || loc == 24;
            }
            catch { return false; }
        }

        private static void Move(object slot, int count)
        {
            try
            {
                var gameType = AccessTools.TypeByName("Game");
                var world = AccessTools.Field(gameType, "World")?.GetValue(null);
                if (world == null) return;
                var hud = AccessTools.Property(gameType, "HUD")?.GetValue(world, null);
                if (hud == null) return;
                _doConsoleAction = _doConsoleAction ?? AccessTools.GetDeclaredMethods(hud.GetType())
                    .FirstOrDefault(x => x.Name == "DoConsoleAction");
                if (_doConsoleAction == null) return;
                _pending = count;
                _inMove = true;
                try { _doConsoleAction.Invoke(hud, new object[] { slot }); }
                finally { _pending = 0; _inMove = false; }
            }
            catch (Exception e)
            {
                _pending = 0;
                _inMove = false;
                if (VerboseLogging.Value) SuitePlugin.Log.LogWarning("[Inventory.QuickItemTransfer] move: " + e.Message);
            }
        }

        private static bool PatchMovePanel(Harmony h)
        {
            var t = AccessTools.TypeByName("MoveItemHUD");
            if (t == null) { SuitePlugin.Log.LogWarning("[Inventory.QuickItemTransfer] MoveItemHUD not found"); return false; }
            var showMethod = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "Show");
            if (showMethod == null) { SuitePlugin.Log.LogWarning("[Inventory.QuickItemTransfer] MoveItemHUD.Show not found"); return false; }
            var pf = typeof(QuickItemTransferModule).GetMethod(nameof(BeforeShow), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(showMethod, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static bool BeforeShow(object __instance, object[] __args)
        {
            try
            {
                if (!_inMove) return true;
                if (__args == null || __args.Length < 4) return true;
                if (_pending == 0) return false;
                int max = __args[2] is int c ? c : 1;
                var action = __args[3];
                if (action == null) return true;
                int count = _pending < 0 ? max : Math.Min(_pending, max);
                _pending = 0;
                var invokeMethod = action.GetType().GetMethod("Invoke");
                invokeMethod?.Invoke(action, new object[] { count });
                return false;
            }
            catch (Exception e)
            {
                if (VerboseLogging.Value) SuitePlugin.Log.LogWarning("[Inventory.QuickItemTransfer] show: " + e.Message);
                return true;
            }
        }
    }
}
