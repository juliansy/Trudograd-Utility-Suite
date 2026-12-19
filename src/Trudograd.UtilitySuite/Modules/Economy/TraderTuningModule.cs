using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Trudograd.UtilitySuite.Modules.Economy
{
    /// <summary>Trader cash/restock tuning and right-click panel actions.</summary>
    public sealed class TraderTuningModule : SuiteModule
    {
        public override string Section => "Economy.TraderTuning";
        public override string DisplayName => "商人与交易面板调整";

        internal static ConfigEntry<bool> Verbose;
        internal static ConfigEntry<int> BarterMoney200BonusMultiplier;
        internal static ConfigEntry<int> BarterRestockSpeedMultiplier;
        internal static ConfigEntry<bool> RightClickLiquidate;
        internal static ConfigEntry<bool> ContainerRightClickLiquidate;
        internal static ConfigEntry<bool> RightClickBlankClose;
        internal static bool CashbackBoostFired;
        internal static bool SuppressCashbackBoost;
        internal static BarterHUD PendingBarter;
        internal static Character PendingTrader;
        internal static int PendingPreMoney;
        internal static float PendingRefreshAt;
        internal static float PendingUntil;
        internal static bool PendingBoostDone;
        internal static float PendingNextCheck;

        public override void BindOptions(ConfigFile config)
        {
            Verbose = config.Bind(Section, "VerboseLogging", false, "输出模块调试日志。");
            BarterMoney200BonusMultiplier = config.Bind(Section, "CashBonusAtBarter200Multiplier", 10,
                new ConfigDescription("讨价还价 200 级『商人的现金增加100%』效果的倍率。现金 = 基础 × (1 + 倍率)。10 = +1000%（11 倍）。",
                    new AcceptableValueRange<int>(1, 100)));
            BarterRestockSpeedMultiplier = config.Bind(Section, "RestockSpeedAtBarter250Multiplier", 10,
                new ConfigDescription("讨价还价 250 级『商人更新库存的速度翻倍』的增强倍率，原版为 2（间隔减半）。10 表示刷时间隔 ÷10。",
                    new AcceptableValueRange<int>(1, 100)));
            RightClickLiquidate = config.Bind(Section, "RightClickTraderExitLiquidatesStock", true,
                "在交易面板右键点击右下角退出按钮：把商人库存按原价值折算成现金并清空库存。");
            ContainerRightClickLiquidate = config.Bind(Section, "RightClickContainerExitLiquidatesContents", true,
                "在容器拾取面板右键点击右下角退出按钮：把右侧容器物品折算成现金放进容器并清空。");
            RightClickBlankClose = config.Bind(Section, "RightClickBlankAreaClosesPanel", true,
                "在背包/容器拾取/交易面板空白处点击右键，关闭当前面板。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            foreach (var t in typeof(Patches).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                h.CreateClassProcessor(t).Patch();
            SuitePlugin.Log.LogInfo("[Economy.TraderTuning] loaded (cash multiplier x" + BarterMoney200BonusMultiplier.Value
                + ", restock speed x" + BarterRestockSpeedMultiplier.Value + ")");
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
            PendingBarter = null;
            PendingTrader = null;
            SuppressCashbackBoost = false;
        }

        public override void OnUpdate()
        {
            if (PendingBarter == null) return;
            float now = Time.unscaledTime;
            if (now < PendingNextCheck) return;
            PendingNextCheck = now + 0.4f;
            InvalidateBarter(PendingBarter);
            if (!PendingBoostDone && PendingTrader != null && now >= PendingRefreshAt)
            {
                int cur = TraderRefresher.GetMoneyCount(PendingTrader);
                if (cur <= 0 && now < PendingUntil)
                {
                    PendingRefreshAt = now + 0.4f;
                }
                else
                {
                    PendingBoostDone = true;
                    if (PlayerHasSkillPerk(95))
                        TraderRefresher.ApplyMoneyBoost(PendingTrader, PendingPreMoney, "补货刷新");
                    SuppressCashbackBoost = false;
                    InvalidateBarter(PendingBarter);
                }
            }
            if (now >= PendingUntil)
            {
                PendingBarter = null;
                PendingTrader = null;
                PendingBoostDone = true;
                SuppressCashbackBoost = false;
            }
        }

        private static void InvalidateBarter(BarterHUD b)
        {
            TraderRefresher.RefreshBarterUI(b);
        }
        internal static bool PlayerHasSkillPerk(int id)
        {
            try
            {
                var cc = Game.World?.Player?.CharacterComponent;
                return cc != null && cc.HasSkillPerk((SkillPerk)id);
            }
            catch { return false; }
        }
    }

    internal static class Patches
    {
        // 200 级：商人现金增加 100% → 增加 (100% × Money200BonusMultiplier)
        [HarmonyPatch(typeof(GoodsAndMoneyNode), "GetCashback")]
        internal static class PatchGetCashback
        {
            private static void Postfix(int cost, ref int __result)
            {
                if (!TraderTuningModule.PlayerHasSkillPerk(95)) return; // 95 = Barter_Money_2（200级）
                if (TraderTuningModule.SuppressCashbackBoost) return; // 右键刷新时先让原版算出随机基数
                TraderTuningModule.CashbackBoostFired = true;
                int extra = cost * TraderTuningModule.BarterMoney200BonusMultiplier.Value;
                __result = cost + extra;
                if (TraderTuningModule.Verbose.Value)
                    SuitePlugin.Log.LogInfo("[现金] GetCashback cost=" + cost + " -> " + __result);
            }
        }

        // 250 级：商人刷新间隔的除数从原版 2 改为配置值
        [HarmonyPatch(typeof(TimeDateTriggerNode), "OnUpdate")]
        internal static class PatchTimeDateTrigger
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var list = new List<CodeInstruction>(instructions);
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].opcode == OpCodes.Ldc_I4_2 &&
                        i + 1 < list.Count && list[i + 1].opcode == OpCodes.Conv_I8)
                    {
                        list[i] = new CodeInstruction(OpCodes.Ldc_I4,
                            Math.Max(1, TraderTuningModule.BarterRestockSpeedMultiplier.Value));
                    }
                }
                return list;
            }
        }

        // 右键交易面板退出按钮：刷新商人库存
        [HarmonyPatch(typeof(ButtonClickHandler), "OnPointerClick")]
        internal static class PatchButtonClickHandler
        {
            private static void Postfix(ButtonClickHandler __instance, PointerEventData eventData)
            {
                if (eventData == null || eventData.button != PointerEventData.InputButton.Right) return;
                if (__instance == null) return;
                var ev = AccessTools.Field(typeof(ButtonClickHandler), "leftClick")?.GetValue(__instance) as UnityEventBase;
                TraderRefresher.TryHandleRightClick(__instance.gameObject, ev);
            }
        }

        [HarmonyPatch(typeof(Button), "OnPointerClick")]
        internal static class PatchUnityButtonClick
        {
            private static void Postfix(Button __instance, PointerEventData eventData)
            {
                if (eventData == null || eventData.button != PointerEventData.InputButton.Right) return;
                if (__instance == null) return;
                TraderRefresher.TryHandleRightClick(__instance.gameObject, __instance.onClick);
            }
        }

        // 打开交易面板时确保现金倍率生效（自然补货/特殊商人也覆盖）
        [HarmonyPatch(typeof(BarterHUD), "Prepare")]
        internal static class PatchBarterPrepare
        {
            private static void Postfix(BarterHUD __instance)
            {
                TraderRefresher.TryApplyMoneyOnOpen(__instance);
            }
        }

        [HarmonyPatch(typeof(BarterHUD), "Update")]
        internal static class PatchBarterUpdate
        {
            private static void Postfix(BarterHUD __instance)
            {
                PanelCloseHelper.TryClose(__instance);
            }
        }

        [HarmonyPatch(typeof(PocketHUD), "Update")]
        internal static class PatchPocketUpdate
        {
            private static void Postfix(PocketHUD __instance)
            {
                PanelCloseHelper.TryClose(__instance);
            }
        }

        [HarmonyPatch(typeof(InventoryHUD), "Update")]
        internal static class PatchInventoryUpdate
        {
            private static void Postfix(InventoryHUD __instance)
            {
                PanelCloseHelper.TryClose(__instance);
            }
        }

        // 先于 QuickItemTransfer / 原版处理，记录本次右键/左键是否落在物品槽上。
        [HarmonyPatch(typeof(InventorySlot), "OnPointerDown")]
        internal static class PatchInventorySlotPointerDown
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix()
            {
                PanelCloseHelper.NotifyPointerDown();
            }
        }
    }

    internal static class PanelCloseHelper
    {
        internal static int LastSlotPointerFrame = -1;

        internal static void NotifyPointerDown()
        {
            LastSlotPointerFrame = Time.frameCount;
        }

        internal static void TryClose(MonoBehaviour panel)
        {
            try
            {
                if (panel == null || !TraderTuningModule.RightClickBlankClose.Value) return;
                if (!Input.GetMouseButtonDown(1)) return;
                // 组合键右键（如 QuickItemTransfer 的 Ctrl+右键移动）不当作空白右键关闭。
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                    Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
                    Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
                    return;
                // 本帧的指针按下落在物品槽上：即使移动后槽位消失，也不应触发空白右键关闭。
                if (LastSlotPointerFrame == Time.frameCount) return;
                var show = panel.GetType().GetMethod("IsShow",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (show == null || !(bool)show.Invoke(panel, null)) return;

                var hud = Game.World?.HUD;
                if (hud == null) return;
                var itemMenu = AccessTools.Field(typeof(PlayerHUD), "itemMenu")?.GetValue(hud) as ItemMenuHUD;
                if (itemMenu != null && itemMenu.IsShow()) return;
                var moveItem = AccessTools.Field(typeof(PlayerHUD), "moveItem")?.GetValue(hud) as MoveItemHUD;
                if (moveItem != null && moveItem.IsShow()) return;
                var dragging = typeof(PlayerHUD).GetProperty("ItemDragging",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (dragging != null && dragging.GetValue(hud) is bool isDragging && isDragging) return;
                if (!IsBlankRightClick()) return;

                var close = panel.GetType().GetMethod("Close",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (close == null) return;
                close.Invoke(panel, null);
                if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogInfo("[右键关闭] " + panel.GetType().Name);
            }
            catch (Exception e)
            {
                if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogDebug("[右键关闭] 失败：" + e.Message);
            }
        }

        private static bool IsBlankRightClick()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = Input.mousePosition };
            var results = new List<RaycastResult>();
            es.RaycastAll(data, results);
            foreach (var r in results)
            {
                if (r.gameObject == null) continue;
                if (r.gameObject.GetComponentInParent<Selectable>() != null) return false;
                if (r.gameObject.GetComponentInParent<ButtonClickHandler>() != null) return false;
                if (r.gameObject.GetComponentInParent<InventorySlot>() != null) return false;
            }
            return true;
        }
    }

    internal static class TraderRefresher
    {
        private sealed class MoneyBoostState
        {
            public int Base;
            public int Boosted;
            public int Multiplier;
            public string Stamp;
        }

        private static readonly Dictionary<Character, MoneyBoostState> MoneyStates =
            new Dictionary<Character, MoneyBoostState>();
        private static readonly Dictionary<Character, bool> GoodsNodeCache =
            new Dictionary<Character, bool>();

        private static readonly FieldInfo OwnerField =
            typeof(Inventory).GetField("_owner", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo RightInvField =
            typeof(BarterHUD).GetField("mRightInventory", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo PocketRightInvField =
            typeof(PocketHUD).GetField("mRightInventory", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly MethodInfo InvalidateMethod =
            typeof(BarterHUD).GetMethod("Invalidate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        internal static void TryHandleRightClick(GameObject go, UnityEventBase leftClickEvent)
        {
            if (!TraderTuningModule.RightClickLiquidate.Value && !TraderTuningModule.ContainerRightClickLiquidate.Value) return;
            var hud = Game.World?.HUD;
            var barter = hud?.Barter;
            if (barter != null && barter.IsShow() && TraderTuningModule.RightClickLiquidate.Value)
            {
                string path = PathOf(go != null ? go.transform : null);
                bool wiredClose = IsCloseWired(leftClickEvent);
                bool nameHint = HasCloseNameHint(go);
                bool inBarter = go != null && go.transform.IsChildOf(barter.transform);

                if (TraderTuningModule.Verbose.Value)
                    SuitePlugin.Log.LogInfo("[右键] " + path + " wiredClose=" + wiredClose + " nameHint=" + nameHint + " inBarter=" + inBarter);

                // 优先：左键事件指向 Close/关闭类方法；其次：对象名含 Close/Exit/Back；
                // 兜底：交易面板内的非物品按钮（ButtonClickHandler / 按钮）右键刷新。
                if (!wiredClose && !nameHint && !inBarter) return;

                bool ok = LiquidateTrader(barter);
                SuitePlugin.Log.LogInfo((ok ? "[平仓] 已强制平仓商人库存：" : "[平仓] 平仓失败：") + path);
                return;
            }

            var pocket = AccessTools.Field(typeof(PlayerHUD), "Pocket")?.GetValue(hud) as PocketHUD;
            if (pocket != null && pocket.IsShow() && TraderTuningModule.ContainerRightClickLiquidate.Value)
            {
                string path = PathOf(go != null ? go.transform : null);
                bool wiredClose = IsCloseWired(leftClickEvent);
                bool nameHint = HasCloseNameHint(go);
                if (!wiredClose && !nameHint) return;
                bool ok = LiquidateContainer(pocket);
                SuitePlugin.Log.LogInfo((ok ? "[平仓] 已强制平仓容器：": "[平仓] 容器平仓失败：") + path);
                return;
            }
        }

        internal static bool LiquidateContainer(PocketHUD pocket)
        {
            try
            {
                if (pocket == null) return false;
                var inv = PocketRightInvField?.GetValue(pocket) as Inventory;
                if (inv == null) { SuitePlugin.Log.LogInfo("[平仓] 失败：容器 mRightInventory 为空"); return false; }
                var moneyProto = MoneyProtoField?.GetValue(Game.World) as EntityProto;
                var items = inv.GetItems();
                if (items == null) return false;

                long total = 0;
                int stacks = 0;
                int units = 0;
                var toRemove = new List<Item>();
                foreach (var item in items.ToArray())
                {
                    if (item == null) continue;
                    var proto = item.Prototype;
                    if (proto == null) continue;
                    if (proto == moneyProto || string.Equals(proto.name, "Money", StringComparison.OrdinalIgnoreCase))
                        continue;
                    int cost = item.GetCost();
                    if (cost > 0) total += cost;
                    stacks++;
                    units += Math.Max(1, item.Count);
                    toRemove.Add(item);
                }
                foreach (var item in toRemove)
                {
                    try { inv.Remove(item); }
                    catch { item.Count = 0; }
                }
                try { inv.Invalidate(); } catch { }

                int cur = GetInventoryMoneyCount(inv);
                long newMoney = (long)cur + total;
                if (newMoney > 500000000L) newMoney = 500000000L;
                SetInventoryMoneyCount(inv, (int)newMoney);
                var rightBackpack = typeof(PocketHUD).GetField("RightBackpack",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(pocket) as BackpackHUD;
                try { rightBackpack?.Show(inv); } catch { }
                try
                {
                    typeof(PocketHUD).GetMethod("Invalidate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        ?.Invoke(pocket, null);
                }
                catch { }
                SuitePlugin.Log.LogInfo("[平仓] 清空容器 " + stacks + " 个物品堆（共 " + units +
                                   " 件），折算 " + total + " 卢布，容器现金 " + cur + " -> " + newMoney);
                return true;
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[平仓] 容器平仓失败：" + e);
                return false;
            }
        }

        private static int GetInventoryMoneyCount(Inventory inv)
        {
            try
            {
                var proto = MoneyProtoField?.GetValue(Game.World) as EntityProto;
                if (inv == null || proto == null) return 0;
                var it = inv.FindSame(proto);
                return it != null ? it.Count : 0;
            }
            catch { return 0; }
        }

        private static void SetInventoryMoneyCount(Inventory inv, int count)
        {
            try
            {
                var proto = MoneyProtoField?.GetValue(Game.World) as EntityProto;
                if (inv == null || proto == null) return;
                var it = inv.FindSame(proto);
                if (it == null)
                {
                    if (count <= 0) return;
                    it = proto.CreateEntity() as Item;
                    if (it == null) return;
                    inv.Add(it, false);
                }
                it.Count = count < 0 ? 0 : count;
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[平仓] 设置容器现金失败：" + e.Message);
            }
        }

        private static string PathOf(Transform t)
        {
            if (t == null) return "<null>";
            var parts = new List<string>();
            int guard = 0;
            while (t != null && guard++ < 12)
            {
                parts.Add(t.name);
                t = t.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static bool HasCloseNameHint(GameObject go)
        {
            if (go == null) return false;
            string s = go.name.ToLowerInvariant();
            return s.Contains("close") || s.Contains("exit") || s.Contains("back") ||
                   s.Contains("关闭") || s.Contains("退出") || s.Contains("返回");
        }

        private static bool IsCloseWired(UnityEventBase ev)
        {
            if (ev == null) return false;
            try
            {
                int n = ev.GetPersistentEventCount();
                for (int i = 0; i < n; i++)
                {
                    var target = ev.GetPersistentTarget(i);
                    string method = ev.GetPersistentMethodName(i) ?? "";
                    string ml = method.ToLowerInvariant();
                    if (ml.Contains("close") || ml.Contains("exit") || ml.Contains("barter") ||
                        ml.Contains("window") || ml.Contains("modal"))
                        return true;
                    if (target is BarterHUD || target is PlayerHUD) return true;
                }
            }
            catch { }
            return false;
        }

        internal static bool RefreshTrader(BarterHUD barter)
        {
            try
            {
                var inv = RightInvField?.GetValue(barter) as Inventory;
                if (inv == null) { SuitePlugin.Log.LogInfo("[刷新] 失败：mRightInventory 为空"); return false; }
                var owner = OwnerField?.GetValue(inv);
                if (owner == null) { SuitePlugin.Log.LogInfo("[刷新] 失败：商人背包 owner 为空"); return false; }
                var trader = owner as Character;
                if (trader == null)
                {
                    SuitePlugin.Log.LogInfo("[刷新] 失败：owner 不是 Character，实际为 " + owner.GetType().FullName);
                    return false;
                }

                // 防止连续右键时重复启动补货分支，导致库存被清空或状态错乱。
                float nowClick = Time.unscaledTime;
                if (TraderTuningModule.PendingBarter != null && nowClick < TraderTuningModule.PendingUntil)
                {
                    if (TraderTuningModule.Verbose.Value)
                        SuitePlugin.Log.LogInfo("[刷新] 上一轮刷新尚未结束，忽略重复点击");
                    return true;
                }

                string behaviorPath = null;
                try { behaviorPath = trader.BehaviorPath; } catch (Exception ex) { SuitePlugin.Log.LogInfo("[刷新] 读取 BehaviorPath 异常：" + ex.Message); }
                if (string.IsNullOrEmpty(behaviorPath))
                {
                    SuitePlugin.Log.LogInfo("[刷新] 失败：BehaviorPath 为空（BehaviorID=" + SafeBehaviorId(trader) + "），改用时间戳重置");
                    return ForceByTimestamp(trader, barter, null, new List<string> { "GOODS_TRADER", "GOODS_TIMER" });
                }

                CharacterComponent cc = null;
                var behaviors = Game.World?.Behaviors;
                int bCount = behaviors != null ? behaviors.Count : -1;
                if (behaviors != null)
                {
                    foreach (var b in behaviors)
                    {
                        var c = b as CharacterComponent;
                        if (c != null && ReferenceEquals(c.Character, trader))
                        {
                            cc = c;
                            break;
                        }
                    }
                }
                if (cc == null)
                {
                    foreach (var c in UnityEngine.Object.FindObjectsOfType<CharacterComponent>())
                    {
                        if (c != null && ReferenceEquals(c.Character, trader))
                        {
                            cc = c;
                            break;
                        }
                    }
                }
                if (cc == null)
                {
                    SuitePlugin.Log.LogInfo("[刷新] 失败：找不到商人 CharacterComponent（Behaviors 数量=" + bCount + "），改用时间戳重置");
                    return ForceByTimestamp(trader, barter, null, new List<string> { "GOODS_TRADER", "GOODS_TIMER" });
                }

                var asm = typeof(Game).Assembly;
                var stateNodeType = asm.GetType("StateNode");
                var cacheType = asm.GetType("CacheGameData");
                var load = cacheType?.GetMethod("LoadSequenceFromPath",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (stateNodeType == null || load == null)
                {
                    SuitePlugin.Log.LogInfo("[刷新] 失败：找不到 StateNode/CacheGameData（stateNode=" + (stateNodeType != null) + ", load=" + (load != null) + "），改用时间戳重置");
                    return ForceByTimestamp(trader, barter, null, new List<string> { "GOODS_TRADER", "GOODS_TIMER" });
                }

                object root = load.Invoke(null, new object[] { behaviorPath });
                if (root == null)
                {
                    SuitePlugin.Log.LogInfo("[刷新] 失败：行为图加载为空，路径=" + behaviorPath + "，改用时间戳重置");
                    return ForceByTimestamp(trader, barter, cc, new List<string> { "GOODS_TRADER", "GOODS_TIMER" });
                }

                var subStatesField = stateNodeType.GetField("SubStates",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var gameObjectField = stateNodeType.GetField("gameObject",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                var timerKeys = new List<string>();
                CollectTimerKeys(root, subStatesField, timerKeys);
                if (timerKeys.Count == 0)
                {
                    timerKeys.Add("GOODS_TRADER");
                    timerKeys.Add("GOODS_TIMER");
                }
                if (TraderTuningModule.Verbose.Value)
                    SuitePlugin.Log.LogInfo("[刷新] 计时键=" + string.Join(",", timerKeys));

                object branch = FindTimerBranch(root, subStatesField, timerKeys);
                if (branch == null)
                {
                    SuitePlugin.Log.LogInfo("[刷新] 未找到补货分支，改走时间戳重置：" + string.Join(",", timerKeys));
                    return ForceByTimestamp(trader, barter, cc, timerKeys);
                }

                int preMoney = GetMoneyCount(trader);
                TraderTuningModule.CashbackBoostFired = false;
                // 手动补货期间先暂停 GetCashback 加成，分支结束后统一乘一次倍率，
                // 避免 GoodsAndMoneyNode 与后续 ApplyMoneyBoost 重复叠加。
                TraderTuningModule.SuppressCashbackBoost = true;
                var playState = typeof(Game).GetMethod("PlayState",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                playState?.Invoke(Game.World, new object[] { branch, cc.gameObject, false });
                TraderTuningModule.PendingBarter = barter;
                TraderTuningModule.PendingTrader = trader;
                TraderTuningModule.PendingPreMoney = preMoney;
                TraderTuningModule.PendingBoostDone = false;
                float now2 = Time.unscaledTime;
                TraderTuningModule.PendingRefreshAt = now2 + 1.2f;
                TraderTuningModule.PendingUntil = now2 + 4.0f;
                TraderTuningModule.PendingNextCheck = now2 + 0.1f;
                RefreshBarterUI(barter);
                SuitePlugin.Log.LogInfo("[刷新] 已执行完整补货分支：" + string.Join(",", timerKeys));
                return true;
            }
            catch (Exception e)
            {
                TraderTuningModule.SuppressCashbackBoost = false;
                SuitePlugin.Log.LogWarning("[刷新] 刷新失败：" + e);
                return false;
            }
        }

        internal static bool LiquidateTrader(BarterHUD barter)
        {
            try
            {
                if (barter == null) return false;
                var inv = RightInvField?.GetValue(barter) as Inventory;
                if (inv == null) { SuitePlugin.Log.LogInfo("[平仓] 失败：mRightInventory 为空"); return false; }
                var owner = OwnerField?.GetValue(inv);
                var trader = owner as Character;
                if (trader == null) { SuitePlugin.Log.LogInfo("[平仓] 失败：商人背包 owner 不是 Character"); return false; }
                var traderInv = trader.Inventory;
                if (traderInv == null) return false;

                var moneyProto = MoneyProtoField?.GetValue(Game.World) as EntityProto;
                var items = traderInv.GetItems();
                if (items == null) return false;

                long total = 0;
                int stacks = 0;
                int units = 0;
                var toRemove = new List<Item>();
                foreach (var item in items.ToArray())
                {
                    if (item == null) continue;
                    var proto = item.Prototype;
                    if (proto == null) continue;
                    if (proto == moneyProto || string.Equals(proto.name, "Money", StringComparison.OrdinalIgnoreCase))
                        continue;

                    int cost = item.GetCost();
                    if (cost > 0) total += cost;
                    stacks++;
                    units += Math.Max(1, item.Count);
                    toRemove.Add(item);
                }

                foreach (var item in toRemove)
                {
                    try { traderInv.Remove(item); }
                    catch { item.Count = 0; }
                }
                try { traderInv.Invalidate(); } catch { }

                // 强制平仓始终按物品原价值 1:1 折算，不应用技能倍率。
                long gain = total;

                int cur = GetMoneyCount(trader);
                long newMoney = (long)cur + gain;
                if (newMoney > 500000000L) newMoney = 500000000L;
                SetMoneyCount(trader, (int)newMoney);

                MoneyStates[trader] = new MoneyBoostState
                {
                    Base = (int)Math.Min(500000000L, (long)cur + total),
                    Boosted = (int)newMoney,
                    Multiplier = TraderTuningModule.BarterMoney200BonusMultiplier.Value,
                    Stamp = GetRestockStamp(trader)
                };

                RefreshBarterUI(barter);
                SuitePlugin.Log.LogInfo("[平仓] 清空 " + stacks + " 个物品堆（共 " + units +
                                   " 件），折算 " + total + " 卢布，现金 " + cur + " -> " + newMoney);
                return true;
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[平仓] 平仓失败：" + e);
                return false;
            }
        }

        internal static void TryApplyMoneyOnOpen(BarterHUD barter)
        {
            try
            {
                if (barter == null) return;
                if (!TraderTuningModule.PlayerHasSkillPerk(95)) return;
                var inv = RightInvField?.GetValue(barter) as Inventory;
                if (inv == null) return;
                var trader = OwnerField?.GetValue(inv) as Character;
                if (trader == null) return;
                // 普通商人走 GoodsAndMoneyNode，已在补货时由 GetCashback 补丁加成；
                // 这里只处理直接写现金的特殊商人，避免同一笔现金重复乘倍率。
                if (TraderUsesGoodsNode(trader)) return;
                ApplyMoneyBoost(trader, 0, "打开交易");
            }
            catch (Exception e)
            {
                if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogWarning("[现金] 打开交易加成失败：" + e.Message);
            }
        }

        private static bool TraderUsesGoodsNode(Character trader)
        {
            if (trader == null) return true;
            if (GoodsNodeCache.TryGetValue(trader, out bool cached))
                return cached;

            bool result = true;
            try
            {
                string behaviorPath = trader.BehaviorPath;
                if (!string.IsNullOrEmpty(behaviorPath))
                {
                    var asm = typeof(Game).Assembly;
                    var stateNodeType = asm.GetType("StateNode");
                    var cacheType = asm.GetType("CacheGameData");
                    var load = cacheType?.GetMethod("LoadSequenceFromPath",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (stateNodeType != null && load != null)
                    {
                        object root = load.Invoke(null, new object[] { behaviorPath });
                        if (root != null)
                        {
                            var subStatesField = stateNodeType.GetField("SubStates",
                                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            result = FindNode(root, subStatesField, "GoodsAndMoneyNode",
                                new HashSet<object>(ReferenceComparer.Instance)) != null;
                        }
                    }
                }
            }
            catch { }
            GoodsNodeCache[trader] = result;
            return result;
        }

        private static string GetRestockStamp(Character trader)
        {
            try
            {
                if (trader == null) return "";
                var m = trader.GetType().GetMethod("GetValueOrZero",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(string) }, null);
                if (m == null) return "";
                object a = m.Invoke(trader, new object[] { "GOODS_TRADER" });
                object b = m.Invoke(trader, new object[] { "GOODS_TIMER" });
                return Convert.ToString(a) + "|" + Convert.ToString(b);
            }
            catch { return ""; }
        }

        private static bool ForceByTimestamp(Character trader, BarterHUD barter, CharacterComponent cc, List<string> keys)
        {
            try
            {
                if (keys == null || keys.Count == 0)
                    keys = new List<string> { "GOODS_TRADER", "GOODS_TIMER" };
                foreach (var k in keys)
                {
                    if (!string.IsNullOrEmpty(k)) trader.AddKeyValue(k, "0");
                }
                if (cc == null)
                {
                    var bs = Game.World?.Behaviors;
                    if (bs != null)
                    {
                        foreach (var b in bs)
                        {
                            var c = b as CharacterComponent;
                            if (c != null && ReferenceEquals(c.Character, trader)) { cc = c; break; }
                        }
                    }
                }
                if (cc == null)
                {
                    foreach (var c in UnityEngine.Object.FindObjectsOfType<CharacterComponent>())
                    {
                        if (c != null && ReferenceEquals(c.Character, trader)) { cc = c; break; }
                    }
                }
                if (cc != null)
                {
                    cc.NeedUpdate(true);
                    SuitePlugin.Log.LogInfo("[刷新] 已重置时间戳并请求行为更新：" + string.Join(",", keys));
                }
                else
                {
                    SuitePlugin.Log.LogInfo("[刷新] 已重置时间戳（未找到 CharacterComponent）：" + string.Join(",", keys));
                }
                TraderTuningModule.CashbackBoostFired = false;
                TraderTuningModule.PendingBarter = barter;
                TraderTuningModule.PendingTrader = trader;
                TraderTuningModule.PendingPreMoney = GetMoneyCount(trader);
                TraderTuningModule.PendingBoostDone = false;
                float now = Time.unscaledTime;
                TraderTuningModule.PendingRefreshAt = now + 1.5f;
                TraderTuningModule.PendingUntil = now + 5f;
                TraderTuningModule.PendingNextCheck = now + 0.4f;
                return true;
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[刷新] 时间戳重置失败：" + e.Message);
                return false;
            }
        }

        private static object FindTimerBranch(object root, FieldInfo subStatesField, List<string> keys)
        {
            if (root == null) return null;
            var visited = new HashSet<object>(ReferenceComparer.Instance);
            var stack = new Stack<object>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                if (n == null || visited.Contains(n)) continue;
                visited.Add(n);
                string tn = n.GetType().Name;
                if (tn == "TimeDateTriggerNode" || tn == "HasTimeDateComeNode")
                {
                    try
                    {
                        var f = n.GetType().GetField("offsetValue",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        var v = f?.GetValue(n) as string;
                        if (!string.IsNullOrEmpty(v) && (keys == null || keys.Count == 0 || keys.Contains(v)))
                        {
                            var subs = subStatesField?.GetValue(n) as Array;
                            if (subs != null && subs.Length > 0 && subs.GetValue(0) != null)
                                return subs.GetValue(0);
                        }
                    }
                    catch { }
                }
                var subs2 = subStatesField?.GetValue(n) as Array;
                if (subs2 != null)
                {
                    foreach (var s in subs2) if (s != null) stack.Push(s);
                }
            }
            return null;
        }

        private static void CollectTimerKeys(object node, FieldInfo subStatesField, List<string> keys)
        {
            if (node == null) return;
            var visited = new HashSet<object>(ReferenceComparer.Instance);
            var stack = new Stack<object>();
            stack.Push(node);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                if (n == null || visited.Contains(n)) continue;
                visited.Add(n);
                string tn = n.GetType().Name;
                if (tn == "TimeDateTriggerNode" || tn == "HasTimeDateComeNode")
                {
                    try
                    {
                        var f = n.GetType().GetField("offsetValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        var v = f?.GetValue(n) as string;
                        if (!string.IsNullOrEmpty(v) && v.IndexOf("GOODS", StringComparison.OrdinalIgnoreCase) >= 0 && !keys.Contains(v))
                            keys.Add(v);
                    }
                    catch { }
                }
                var subs = subStatesField?.GetValue(n) as Array;
                if (subs != null)
                    foreach (var s in subs) if (s != null) stack.Push(s);
            }
        }

        private static readonly FieldInfo MoneyProtoField =
            typeof(Game).GetField("m_MoneyProto", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        internal static int GetMoneyCount(Character trader)
        {
            try
            {
                if (trader == null) return 0;
                var proto = MoneyProtoField?.GetValue(Game.World) as EntityProto;
                if (proto == null) return 0;
                var it = trader.Inventory?.FindSame(proto);
                return it != null ? it.Count : 0;
            }
            catch { return 0; }
        }

        internal static void SetMoneyCount(Character trader, int count)
        {
            try
            {
                if (trader == null) return;
                var proto = MoneyProtoField?.GetValue(Game.World) as EntityProto;
                if (proto == null) return;
                var inv = trader.Inventory;
                if (inv == null) return;
                var it = inv.FindSame(proto);
                if (it == null)
                {
                    if (count <= 0) return;
                    it = proto.CreateEntity() as Item;
                    if (it == null) return;
                    inv.Add(it, false);
                }
                it.Count = count < 0 ? 0 : count;
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[现金] 设置失败：" + e.Message);
            }
        }

        internal static void ApplyStableMoney(Character trader, int baseMoney, string reason)
        {
            try
            {
                if (!TraderTuningModule.PlayerHasSkillPerk(95)) return;
                int baseAmt = baseMoney > 0 ? baseMoney : GetMoneyCount(trader);
                if (baseAmt <= 0)
                {
                    if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogInfo("[现金] 基准为 0（" + reason + "）");
                    return;
                }
                long total = (long)baseAmt * (1L + TraderTuningModule.BarterMoney200BonusMultiplier.Value);
                if (total > 500000000L) total = 500000000L;
                SetMoneyCount(trader, (int)total);
                MoneyStates[trader] = new MoneyBoostState
                {
                    Base = baseAmt,
                    Boosted = (int)total,
                    Multiplier = TraderTuningModule.BarterMoney200BonusMultiplier.Value,
                    Stamp = GetRestockStamp(trader)
                };
                if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogInfo("[现金] " + reason + "：基准 " + baseAmt + " -> " + total);
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[现金] 稳定倍率失败：" + e.Message);
            }
        }

        internal static void RefreshBarterUI(BarterHUD barter)
        {
            try
            {
                if (barter == null || !barter.IsShow()) return;
                var t = typeof(BarterHUD);
                var show = t.GetMethod("ShowBackpackWithCost",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (show != null)
                {
                    RebuildBackpack(barter, t, show, "LeftBackpack", "mLeftInventory");
                    RebuildBackpack(barter, t, show, "LeftTradeBackpack", "mLeftTradeInventory");
                    RebuildBackpack(barter, t, show, "RightBackpack", "mRightInventory");
                    RebuildBackpack(barter, t, show, "RightTradeBackpack", "mRightTradeInventory");
                }
                var invCost = t.GetMethod("InvalidateCost",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                invCost?.Invoke(barter, null);
                var inv = t.GetMethod("Invalidate",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                inv?.Invoke(barter, null);
            }
            catch (Exception e)
            {
                if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogWarning("[刷新] 界面刷新失败：" + e.Message);
            }
        }

        private static void RebuildBackpack(BarterHUD barter, Type t, System.Reflection.MethodInfo show,
            string backpackField, string inventoryField)
        {
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var b = t.GetField(backpackField, F)?.GetValue(barter) as BackpackHUD;
            var inv = t.GetField(inventoryField, F)?.GetValue(barter) as Inventory;
            if (b != null && inv != null)
                show.Invoke(barter, new object[] { b, inv, false });
        }

        internal static void ApplyMoneyBoost(Character trader, int preMoney, string reason)
        {
            try
            {
                if (!TraderTuningModule.PlayerHasSkillPerk(95)) return;
                int cur = GetMoneyCount(trader);
                if (cur <= 0)
                {
                    if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogInfo("[现金] 未找到商人现金道具（" + reason + "，刷新前=" + preMoney + "）");
                    return;
                }
                int multiplier = TraderTuningModule.BarterMoney200BonusMultiplier.Value;
                string stamp = GetRestockStamp(trader);
                if (MoneyStates.TryGetValue(trader, out MoneyBoostState state))
                {
                    if (state.Multiplier == multiplier && state.Stamp == stamp)
                    {
                        if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogInfo("[现金] 已加成，跳过多余倍率（" + reason + "）：当前 " + cur);
                        return;
                    }

                    if (state.Stamp == stamp)
                    {
                        long retotal = (long)state.Base * (1L + multiplier);
                        if (retotal > 500000000L) retotal = 500000000L;
                        SetMoneyCount(trader, (int)retotal);
                        state.Boosted = (int)retotal;
                        state.Multiplier = multiplier;
                        if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogInfo("[现金] 倍率配置变化，" + reason + "：基准 " + state.Base + " -> " + retotal);
                        return;
                    }
                }

                long total = (long)cur * (1L + multiplier);
                if (total > 500000000L) total = 500000000L;
                SetMoneyCount(trader, (int)total);
                MoneyStates[trader] = new MoneyBoostState
                {
                    Base = cur,
                    Boosted = (int)total,
                    Multiplier = multiplier,
                    Stamp = stamp
                };
                if (TraderTuningModule.Verbose.Value) SuitePlugin.Log.LogInfo("[现金] " + reason + "：现金 " + cur + " -> " + total);
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogWarning("[现金] 倍率失败：" + e.Message);
            }
        }

        private static string SafeBehaviorId(Character trader)
        {
            try
            {
                var f = typeof(Behavior).GetField("_behaviorID", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                return f != null ? (f.GetValue(trader) as string ?? "<null>") : "<no field>";
            }
            catch { return "<err>"; }
        }

        private static object FindNode(object node, FieldInfo subStatesField, string typeName, HashSet<object> visited)
        {
            if (node == null) return null;
            if (visited.Contains(node)) return null;
            visited.Add(node);
            if (node.GetType().Name == typeName) return node;
            var subs = subStatesField?.GetValue(node) as Array;
            if (subs == null) return null;
            foreach (var s in subs)
            {
                var found = FindNode(s, subStatesField, typeName, visited);
                if (found != null) return found;
            }
            return null;
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object x, object y) { return ReferenceEquals(x, y); }
            public int GetHashCode(object obj) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj); }
        }
    }
}
