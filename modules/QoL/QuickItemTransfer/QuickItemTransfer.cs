using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

namespace QuickItemTransfer
{
    [BepInPlugin("com.julian.quickitemtransfer", "Quick Item Transfer", "1.3.3")]
    public class Plugin : BaseUnityPlugin
    {
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static ConfigEntry<bool> PlainLeftMovesOne;
        internal static ConfigEntry<int> RightClickAmount;
        internal static ConfigEntry<bool> EnableRightClickAmount;
        internal static ConfigEntry<bool> Verbose;
        internal static ConfigEntry<float> SuppressWindow;
        internal static ConfigEntry<bool> EnableOnEquipment;
        internal static ConfigEntry<bool> EnableInCrafting;

        private static MethodInfo _doConsoleAction, _showMethod, _invokeMethod;
        private static PropertyInfo _itemProp;
        private static int _pending = 0;            // 0 无请求 / -1 全部 / >0 指定数量
        private static bool _suppress;              // 本次按下已被我们接管
        private static float _suppressUntil;        // 抬起后继续吞掉点击事件的时间窗口
        private static bool _inMove;                // 正在执行一次 DoConsoleAction
        private static int _lastDownFrame = -1;
        private static object _lastDownSlot;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            PlainLeftMovesOne = Config.Bind("Mouse", "PlainLeftMovesOne", false,
                "普通左键单击是否直接移动 1 个（true 会牺牲原版拖拽手感）。");
            EnableRightClickAmount = Config.Bind("Mouse", "EnableRightClickAmount", true,
                "启用 Ctrl + 右键 移动固定数量。");
            RightClickAmount = Config.Bind("Mouse", "RightClickAmount", 5,
                "Ctrl + 右键 一次移动的数量（不足则全部移动）。");
            EnableOnEquipment = Config.Bind("Mouse", "EnableOnEquipment", false,
                "是否允许在装备槽（武器/护甲/帽子/腰带/配件）上使用组合键移动（默认关闭，避免误把装备脱下）。");
            EnableInCrafting = Config.Bind("Mouse", "EnableInCrafting", false,
                "是否允许在制作界面的材料槽上使用组合键移动（默认关闭，制作流程有自己的数量规则）。");
            SuppressWindow = Config.Bind("Mouse", "SuppressWindow", 0.4f,
                "组合键点击后，继续吞掉点击事件的时间窗口（秒）。0.2-0.5 之间都正常。");
            Verbose = Config.Bind("Debug", "Verbose", false, "输出调试日志。");

            var h = new Harmony("com.julian.quickitemtransfer");
            int n = 0;
            n += PatchSlot(h) ? 1 : 0;
            n += PatchMovePanel(h) ? 1 : 0;
            Log.LogInfo("Quick Item Transfer 1.3.3 loaded (hooks=" + n + ")");
        }

        // ---------- 槽位事件 ----------

        private static bool PatchSlot(Harmony h)
        {
            var t = AccessTools.TypeByName("InventorySlot");
            if (t == null) { Log.LogWarning("InventorySlot not found"); return false; }

            _itemProp = AccessTools.Property(t, "Item");

            var pfDown = typeof(Plugin).GetMethod(nameof(BeforePointerDown), BindingFlags.Static | BindingFlags.NonPublic);
            var pfUp = typeof(Plugin).GetMethod(nameof(BeforePointerUp), BindingFlags.Static | BindingFlags.NonPublic);
            var pfClick = typeof(Plugin).GetMethod(nameof(BeforeClick), BindingFlags.Static | BindingFlags.NonPublic);

            int n = 0;
            var mDown = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "OnPointerDown");
            if (mDown != null) { h.Patch(mDown, prefix: new HarmonyMethod(pfDown)); n++; }

            var mUp = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "OnPointerUp");
            if (mUp != null) { h.Patch(mUp, prefix: new HarmonyMethod(pfUp)); n++; }

            var mClick = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "OnPointerClick");
            if (mClick != null) { h.Patch(mClick, prefix: new HarmonyMethod(pfClick)); n++; }

            return n > 0;
        }

        // 按下即处理：早于原版的拖拽/菜单，避免重复移动
        private static bool BeforePointerDown(object __instance, BaseEventData e)
        {
            // 同一帧同一槽位只处理一次，防止重复派发造成一次点击移动两份。
            if (_lastDownFrame == UnityEngine.Time.frameCount &&
                ReferenceEquals(_lastDownSlot, __instance))
            {
                _suppress = true;
                if (Verbose.Value) Log.LogInfo("[down] 同帧重复事件，已忽略");
                return false;
            }
            _lastDownFrame = UnityEngine.Time.frameCount;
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

                if (!EnableOnEquipment.Value && IsEquipmentLocation(__instance))
                    return true;

                if (!EnableInCrafting.Value && IsCraftingLocation(__instance))
                    return true;

                bool shift = IsShift();
                bool ctrl = IsCtrl();

                if (ped.button == PointerEventData.InputButton.Right)
                {
                    if (!EnableRightClickAmount.Value || !ctrl) return true;
                    DoMove(__instance, Math.Min(RightClickAmount.Value, item.Count));
                    _suppress = true;
                    return false;                       // 抑制右键菜单
                }

                if (ped.button != PointerEventData.InputButton.Left) return true;

                if (shift)
                {
                    DoMove(__instance, -1);
                    _suppress = true;
                    return false;
                }

                if (ctrl || PlainLeftMovesOne.Value)
                {
                    DoMove(__instance, 1);
                    _suppress = true;
                    return false;
                }

                return true;                            // 原版：拖拽
            }
            catch (Exception ex)
            {
                if (Verbose.Value) Log.LogWarning("[down] " + ex.Message);
                return true;
            }
        }

        private static bool BeforePointerUp(object __instance, BaseEventData e)
        {
            if (!_suppress) return true;
            _suppressUntil = UnityEngine.Time.unscaledTime + Mathf.Max(0.1f, SuppressWindow.Value);
            return false;                               // 吞掉原版的收尾（取消拖拽/关菜单）
        }

        private static bool BeforeClick(object __instance, BaseEventData e)
        {
            // 连点会被 Unity 累加成 clickCount 2，进而走原版双击（数量滑块）；
            // 只要还在“我们刚处理过”的窗口内，就一并吞掉。
            if (_suppress || UnityEngine.Time.unscaledTime <= _suppressUntil)
            {
                _suppress = false;
                _suppressUntil = 0f;
                return false;
            }
            return true;
        }

        // 装备类槽位：1 主手、2 副手、5 帽子、9 护甲、15 面罩、16 腰带、17-22 配件
        private static bool IsEquipmentLocation(object slot)
        {
            try
            {
                var p = AccessTools.Property(slot.GetType(), "Location");
                if (p == null) return false;
                int loc = Convert.ToInt32(p.GetValue(slot, null));
                return loc == 1 || loc == 2 || loc == 5 || loc == 9 || loc == 15 || loc == 16
                    || (loc >= 17 && loc <= 22);
            }
            catch { return false; }
        }
        // 制作类槽位：10-14 材料/产物格，23 配件物，24 配件列表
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
        private static bool IsShift()
        {
            return UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
        }

        private static bool IsCtrl()
        {
            return UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
        }

        // ---------- 移动 ----------

        private static void DoMove(object slot, int count)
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
                if (Verbose.Value) Log.LogWarning("[move] " + e.Message);
            }
        }

        private static bool PatchMovePanel(Harmony h)
        {
            var t = AccessTools.TypeByName("MoveItemHUD");
            if (t == null) { Log.LogWarning("MoveItemHUD not found"); return false; }

            _showMethod = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "Show");
            if (_showMethod == null) { Log.LogWarning("MoveItemHUD.Show not found"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(BeforeShow), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(_showMethod, prefix: new HarmonyMethod(pf));
            return true;
        }

        // 数量面板出现前截胡：直接执行我们想要的数量，不显示面板
        private static bool BeforeShow(object __instance, object[] __args)
        {
            try
            {
                // 不在我们的 DoConsoleAction 期间时，保持游戏原行为。
                if (!_inMove) return true;
                if (__args == null || __args.Length < 4) return true;

                // 同一次 DoConsoleAction 内若出现第二次 Show（例如多面板分支重复触发），
                // 直接吞掉，避免原版 Show 的“单件自动移动/Shift 全移”再执行一次。
                if (_pending == 0)
                {
                    if (Verbose.Value) Log.LogInfo("[show] 同一次移动中的重复 Show 已抑制");
                    return false;
                }

                int max = __args[2] is int c ? c : 1;
                var action = __args[3];
                if (action == null) return true;

                int count = _pending < 0 ? max : Math.Min(_pending, max);
                _pending = 0;

                _invokeMethod = _invokeMethod ?? action.GetType().GetMethod("Invoke");
                _invokeMethod?.Invoke(action, new object[] { count });

                if (Verbose.Value) Log.LogInfo("[move] 直接移动 " + count + "/" + max);
                return false;                            // 不弹面板
            }
            catch (Exception e)
            {
                if (Verbose.Value) Log.LogWarning("[show] " + e.Message);
                return true;
            }
        }
    }
}




