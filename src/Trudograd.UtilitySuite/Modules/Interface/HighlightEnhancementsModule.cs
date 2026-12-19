using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Trudograd.UtilitySuite.Modules.Common;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    /// <summary>Highlight toggling, expanded search radius, scanner coexistence and living-character labels.</summary>
    public sealed class HighlightEnhancementsModule : SuiteModule
    {
        public override string Section => "Interface.HighlightEnhancements";
        public override string DisplayName => "高亮与扫描辅助";

        internal static ConfigEntry<float> SearchRadiusMultiplier;
        internal static ConfigEntry<bool> ToggleInsteadOfHold;
        internal static ConfigEntry<bool> ShowToggleNotification;
        internal static ConfigEntry<float> NotificationDurationSeconds;
        internal static ConfigEntry<bool> ShowLivingCharacterNames;
        internal static ConfigEntry<int> ScannerWaveBrightness;
        internal static ConfigEntry<bool> MuteScannerSound;
        internal static ConfigEntry<bool> DoNotHighlightEmptyContainers;
        internal static ConfigEntry<string> DoNotHighlightItems;
        internal static ConfigEntry<bool> VerboseLogging;

        private readonly UnityEngine.Events.UnityAction<Scene, LoadSceneMode> _sceneLoaded;

        public HighlightEnhancementsModule()
        {
            _sceneLoaded = (s, m) => Patches.ResetToggle();
        }

        public override void BindOptions(ConfigFile config)
        {
            SearchRadiusMultiplier = config.Bind(Section, "SearchRadiusMultiplier", 3f,
                "高亮搜索半径倍数（原版半径 × 该值）。默认 3；数值越大探测越多、渲染开销越高。");
            ToggleInsteadOfHold = config.Bind(Section, "ToggleInsteadOfHold", true,
                "true = 按一下 ALT 切换高亮；false = 原版按住 ALT 才显示。");
            ShowToggleNotification = config.Bind(Section, "ShowToggleNotification", true,
                "ALT 切换高亮/扫描仪时在左下角显示定时状态提示。");
            NotificationDurationSeconds = config.Bind(Section, "NotificationDurationSeconds", 3f,
                new ConfigDescription("定时提示保持显示的秒数。", new AcceptableValueRange<float>(0.5f, 10f)));
            ShowLivingCharacterNames = config.Bind(Section, "ShowLivingCharacterNames", true,
                "高亮模式下为探测范围内的活体角色显示游戏原生物体名称标签（只显示名字，不绘制人物轮廓）。");
            ScannerWaveBrightness = config.Bind(Section, "ScannerWaveBrightness", 10,
                new ConfigDescription("扫描仪光波亮度：0 关闭光波，10 原版，20 更亮。", new AcceptableValueRange<int>(0, 20)));
            MuteScannerSound = config.Bind(Section, "MuteScannerSound", false,
                "静音扫描仪循环嘀嘀声。");
            DoNotHighlightEmptyContainers = config.Bind(Section, "DoNotHighlightEmptyContainers", true,
                "扫描仪模式下不显示空容器/无物品尸体。");
            DoNotHighlightItems = config.Bind(Section, "DoNotHighlightItems",
                "加热器; 勺子; 叉子; 土豆; 废纸; 废金属; 旧靴子; 照片; 玻璃杯; 盒式磁带; 空瓶; 空罐子; 肥皂; 避孕套; 闹钟",
                "分号分隔的本地化物品名称列表，这些物品不会被高亮。");
            VerboseLogging = config.Bind(Section, "VerboseLogging", false, "输出模块调试日志。");
        }

        public override void OnEnable()
        {
            Patches.Install(new Harmony(HarmonyId));
            SceneManager.sceneLoaded += _sceneLoaded;
            Patches.ResetToggle();
            SuitePlugin.Log.LogInfo("[Interface.HighlightEnhancements] 已加载（半径 ×" + SearchRadiusMultiplier.Value
                + "，切换模式 " + ToggleInsteadOfHold.Value + "）");
        }

        public override void OnDisable()
        {
            SceneManager.sceneLoaded -= _sceneLoaded;
            Harmony.UnpatchID(HarmonyId);
            Patches.ResetToggle();
        }
    }
    internal static class Patches
    {
        private static readonly FieldInfo ModeField =
            typeof(PlayerSelection).GetField("_mode",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private static bool _state;
        private static bool _scannerEnabled = true;
        private static int _flipFrame = -1;
        private static bool _filterEmptyContainers;
        private static HashSet<string> _filterItems = new HashSet<string>();
        private static float _nextFilterRefresh;
        private static float _notifyUntil;
        private static Collider[] _overlapBuffer = new Collider[128];

        private static readonly FieldInfo WaveRadiusField =
            typeof(PlayerSelection).GetField("_waveRadius",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo MaxScanRadiusField =
            typeof(PlayerSelection).GetField("_maxScanRadius",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo FirstScanWaveField =
            typeof(PlayerSelection).GetField("_isFirstScanWave",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly MethodInfo LootScaleMethod =
            typeof(PlayerSelection).GetMethod("GetLootVisibilityScale",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        internal static bool IsNotificationActive => Time.unscaledTime < _notifyUntil;

        public static void ResetToggle()
        {
            _state = false;
            _scannerEnabled = true;
            _flipFrame = -1;
            _notifyUntil = 0f;
        }

        public static void Install(Harmony h)
        {
            TryHook(h, typeof(PlayerSelection), "FindHighlightedLoots", null, null, nameof(FindLootsPrefix));
            TryHook(h, typeof(PlayerSelection), "SetScanner", null, null, nameof(SetScannerPrefix));
            TryHook(h, typeof(InputManager), "GetKeyDown", new[] { typeof(InputManager.Action) },
                nameof(GetKeyDownPostfix), null);
            TryHook(h, typeof(InputManager), "GetKey", new[] { typeof(InputManager.Action) },
                nameof(GetKeyPostfix), null);
            TryHook(h, typeof(StatusHUD), "HasScanner", null, nameof(HasScannerPostfix), null);
            TryHook(h, typeof(PlayerSelection), "FilterHighlightLoot", new[] { typeof(EntityComponent) },
                nameof(FilterHighlightLootPostfix), null);
            TryHook(h, typeof(GameLog), "SetFasLogMode", new[] { typeof(bool) },
                null, nameof(SetFasLogModePrefix));
            TryHook(h, typeof(PlayerSelection), "GetHighlights", null,
                nameof(GetHighlightsPostfix), null);
            TryHook(h, typeof(PlayerSelection), "ShowOutline",
                new[] { typeof(EntityComponent), typeof(PlayerSelection.SelectionType), typeof(float) },
                null, nameof(ShowOutlinePrefix));
            TryHook(h, typeof(PlayerSelection), "GetColorBySelection",
                new[] { typeof(PlayerSelection.SelectionType) },
                null, nameof(GetColorBySelectionPrefix));
            TryHook(h, typeof(PlayerSelection), "GetLootCost",
                new[] { typeof(EntityComponent) },
                nameof(GetLootCostPostfix), null);
            TryHook(h, typeof(CharacterComponent), "PlaySound", null,
                null, nameof(PlaySoundPrefix));
            TryHook(h, typeof(PlayerHUD), "ShowScan", null,
                null, nameof(ShowScanPrefix));
            TryHook(h, typeof(HighlightedObjectView), "OnPointerClick",
                new[] { typeof(UnityEngine.EventSystems.BaseEventData) },
                null, nameof(OnPointerClickPrefix));
        }

        // ---------- 2.6) 高亮模式下复用原生标签显示活体角色名称 ----------
        private static void GetHighlightsPostfix(PlayerSelection __instance,
            ref Dictionary<EntityComponent, Color> __result)
        {
            if (!HighlightEnhancementsModule.ShowLivingCharacterNames.Value || __result == null) return;
            try
            {
                if (Game.World == null || Game.World.Player == null) return;
                CharacterComponent player = Game.World.Player.CharacterComponent;
                if (player == null) return;
                if (Game.World.HUD != null && (Game.World.HUD.HasModal() || Game.World.HUD.InDialog())) return;
                if (Game.World.IsOnWorldMap()) return;

                object modeObj = ModeField != null ? ModeField.GetValue(__instance) : null;
                if (modeObj == null) return;
                int mode = Convert.ToInt32(modeObj);
                if (mode != 0 && mode != 1) return;

                float radius;
                if (mode == 0)
                {
                    bool first = FirstScanWaveField != null &&
                                 Convert.ToBoolean(FirstScanWaveField.GetValue(__instance));
                    object r = first
                        ? (WaveRadiusField != null ? WaveRadiusField.GetValue(__instance) : null)
                        : (MaxScanRadiusField != null ? MaxScanRadiusField.GetValue(__instance) : null);
                    radius = r == null ? 0f : Convert.ToSingle(r);
                }
                else
                {
                    float scale = 1f;
                    if (LootScaleMethod != null)
                        scale = Convert.ToSingle(LootScaleMethod.Invoke(__instance, null));
                    radius = scale * player.Character.Stats.Alertness;
                    float mult = HighlightEnhancementsModule.SearchRadiusMultiplier.Value;
                    if (mult > 0f) radius *= mult;
                }
                if (radius <= 0f) return;

                Vector3 center = player.transform.position;
                int count = Physics.OverlapSphereNonAlloc(center, radius, _overlapBuffer, -5);
                if (count >= _overlapBuffer.Length)
                {
                    _overlapBuffer = new Collider[Mathf.Max(256, count * 2)];
                    count = Physics.OverlapSphereNonAlloc(center, radius, _overlapBuffer, -5);
                }

                Dictionary<EntityComponent, Color> copy = null;
                for (int i = 0; i < count; i++)
                {
                    Collider hit = _overlapBuffer[i];
                    if (hit == null) continue;
                    EntityComponent ec = hit.GetComponent<EntityComponent>();
                    if (ec == null)
                    {
                        ProxyComponent proxy = hit.GetComponent<ProxyComponent>();
                        if (proxy != null) ec = proxy.link;
                    }

                    CharacterComponent cc = ec as CharacterComponent;
                    if (cc == null || cc == player || cc.IsDead() || !cc.isActiveAndEnabled) continue;
                    if (!cc.CanUse()) continue;
                    if (__result.ContainsKey(cc)) continue;

                    if (copy == null)
                        copy = new Dictionary<EntityComponent, Color>(__result);
                    if (!copy.ContainsKey(cc))
                        copy[cc] = Color.white;
                }

                if (copy != null)
                    __result = copy;
            }
            catch (Exception e)
            {
                if (HighlightEnhancementsModule.VerboseLogging.Value) SuitePlugin.Log.LogWarning("[活体标签] " + e.Message);
            }
        }

        private static bool OnPointerClickPrefix(HighlightedObjectView __instance)
        {
            try
            {
                EntityComponent ec = AccessTools.Field(typeof(HighlightedObjectView), "_entityComponent")
                    ?.GetValue(__instance) as EntityComponent;
                CharacterComponent cc = ec as CharacterComponent;
                // 活体角色的名称标签只展示文字，不触发原版的点击/使用逻辑。
                if (cc != null && !cc.IsDead()) return false;
            }
            catch
            {
            }
            return true;
        }

        private static void SetFasLogModePrefix(ref bool __0)
        {
            // 定时提示显示期间，阻止 PlayerHUD.Update 把快速日志悬浮层关掉。
            if (!__0 && IsNotificationActive) __0 = true;
        }

        private static void ShowToggleNotice(string text)
        {
            if (!HighlightEnhancementsModule.ShowToggleNotification.Value) return;
            // 大地图维持原有切换逻辑，但不显示无意义的切换提示。
            if (Game.World != null && Game.World.IsOnWorldMap()) return;
            try
            {
                var log = AccessTools.Field(typeof(PlayerHUD), "Log")?.GetValue(Game.World?.HUD) as GameLog;
                if (log == null) return;
                _notifyUntil = Time.unscaledTime + Math.Max(0.5f, HighlightEnhancementsModule.NotificationDurationSeconds.Value);
                var setMode = typeof(GameLog).GetMethod("SetFasLogMode",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                setMode?.Invoke(log, new object[] { true });
                var fast = typeof(GameLog).GetField("_fastLog",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(log) as FastLogHUD;
                if (fast == null) return;
                var add = typeof(FastLogHUD).GetMethod("AddLog",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                add?.Invoke(fast, new object[] { text });
            }
            catch (Exception e)
            {
                if (HighlightEnhancementsModule.VerboseLogging.Value) SuitePlugin.Log.LogWarning("[提示] " + e.Message);
            }
        }

        private static void TryHook(Harmony h, Type type, string method, Type[] args,
                                    string postfix, string prefix)
        {
            try
            {
                var mi = args == null ? AccessTools.Method(type, method) : AccessTools.Method(type, method, args);
                if (mi == null)
                {
                    SuitePlugin.Log.LogWarning("找不到方法 " + type.Name + "." + method);
                    return;
                }
                var flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
                h.Patch(mi,
                    prefix: prefix == null ? null : new HarmonyMethod(typeof(Patches).GetMethod(prefix, flags)),
                    postfix: postfix == null ? null : new HarmonyMethod(typeof(Patches).GetMethod(postfix, flags)));
                if (HighlightEnhancementsModule.VerboseLogging.Value) SuitePlugin.Log.LogInfo("已挂钩 " + type.Name + "." + method);
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogError("挂钩 " + type.Name + "." + method + " 失败：" + e);
            }
        }

        // ---------- 1) 放大物品高亮的搜索半径 ----------
        private static void FindLootsPrefix(PlayerSelection __instance, ref float __1)
        {
            if (ModeField == null) return;

            // 物品高亮模式（1）在这里放大；扫描波（0）的半径在 SetScanner 里放大
            object mode = ModeField.GetValue(__instance);
            if (mode == null || Convert.ToInt32(mode) != 1) return;

            float mult = HighlightEnhancementsModule.SearchRadiusMultiplier.Value;
            if (mult <= 0f || Math.Abs(mult - 1f) < 0.001f) return;

            float before = __1;
            __1 = before * mult;
            if (HighlightEnhancementsModule.VerboseLogging.Value)
                SuitePlugin.Log.LogInfo(string.Format("[半径] {0:F1} -> {1:F1}", before, __1));
        }

        // 扫描仪半径同时用于探测范围和光波显示上限，放大后两者保持一致。
        private static void SetScannerPrefix(bool __0, ref float __1)
        {
            if (!__0 || __1 <= 0f) return;

            float mult = HighlightEnhancementsModule.SearchRadiusMultiplier.Value;
            if (mult <= 0f || Math.Abs(mult - 1f) < 0.001f) return;

            __1 = __1 * mult;
        }

        // ---------- 2) ALT 改为切换 ----------
        private static void RefreshFilters()
        {
            if (Time.unscaledTime < _nextFilterRefresh) return;
            _nextFilterRefresh = Time.unscaledTime + 0.5f;
            _filterEmptyContainers = HighlightEnhancementsModule.DoNotHighlightEmptyContainers.Value;
            var items = new HashSet<string>();
            string raw = HighlightEnhancementsModule.DoNotHighlightItems.Value;
            if (!string.IsNullOrEmpty(raw))
            {
                foreach (string part in raw.Split(';'))
                {
                    string name = part.Trim();
                    if (name.Length > 0) items.Add(name);
                }
            }
            _filterItems = items;
        }

        private static void FilterHighlightLootPostfix(PlayerSelection.Mode ____mode, EntityComponent entity, ref bool __result)
        {
            if (entity == null) return;
            int mode = Convert.ToInt32(____mode);
            if (!__result)
            {
                if (mode == 0 || mode == 1)
                {
                    if (entity is DoorComponent door && door.door != null && door.door.lockLevel != 0)
                    {
                        __result = true;
                        return;
                    }
                    if (entity is ChestComponent chest0 && chest0.chest != null && chest0.chest.lockLevel != 0)
                    {
                        __result = true;
                        return;
                    }
                }
                return;
            }
            if (mode != 0 && mode != 1) return;
            RefreshFilters();
            if (ShouldFilter(entity))
                __result = false;
        }

        public static void ShowOutlinePrefix(PlayerSelection __instance, EntityComponent entity,
            ref PlayerSelection.SelectionType type, float intensity = 0f)
        {
            if (type != PlayerSelection.SelectionType.Select || entity == null) return;
            try
            {
                if (Game.World.Player.CharacterComponent.Character.Hallucinating.Level != ConditionLevel.Normal) return;
                if (entity is ChestComponent chest && chest.chest != null && chest.chest.lockLevel != 0)
                    type = (PlayerSelection.SelectionType)5;
                else if (entity is DoorComponent door && door.door != null && door.door.lockLevel != 0)
                    type = (PlayerSelection.SelectionType)5;
            }
            catch
            {
            }
        }

        public static bool GetColorBySelectionPrefix(PlayerSelection __instance,
            PlayerSelection.SelectionType type, ref Color __result)
        {
            if (type != (PlayerSelection.SelectionType)5) return true;
            __result = new Color(0.78f, 0.36f, 1.0f, 1.0f);
            return false;
        }

        public static void GetLootCostPostfix(EntityComponent entity, ref int __result)
        {
            if (entity == null || __result != 0) return;
            if (entity is DoorComponent door)
            {
                if (door.door != null && door.door.lockLevel != 0) __result = 100;
                return;
            }
            if (entity is ChestComponent chest)
            {
                if (chest.chest != null && chest.chest.lockLevel != 0) __result = 100;
                return;
            }
            if (entity is CharacterComponent) return;
            if (entity is InteractiveComponent || entity is ItemComponent) __result = 100;
        }

        private static readonly FieldInfo ScannerField =
            typeof(StatusHUD).GetField("_scanner", BindingFlags.Instance | BindingFlags.NonPublic);
        private static StatusHUD _statusHud;

        public static bool PlaySoundPrefix(CharacterComponent __instance, AudioClip sound, float volume,
            CharacterComponent.AudioSourceType type, ref AudioSource __result)
        {
            if (!HighlightEnhancementsModule.MuteScannerSound.Value || sound == null ||
                type != CharacterComponent.AudioSourceType.CharacterLoop) return true;
            if (_statusHud == null) _statusHud = UnityEngine.Object.FindObjectOfType<StatusHUD>();
            if (_statusHud == null) return true;
            var scanner = ScannerField?.GetValue(_statusHud) as ScannerProto;
            if (scanner == null || scanner.Clip == null || sound != scanner.Clip) return true;
            var sources = typeof(CharacterComponent)
                .GetField("_audioSource", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(__instance) as AudioSource[];
            const int CharacterLoopIndex = 1;
            if (sources != null && sources.Length > CharacterLoopIndex)
                sources[CharacterLoopIndex]?.Stop();
            __result = null;
            return false;
        }

        public static bool ShowScanPrefix(PlayerHUD __instance, ref float waveAlpha)
        {
            int brightness = HighlightEnhancementsModule.ScannerWaveBrightness.Value;
            if (brightness == 10) return true;
            if (brightness <= 0)
            {
                __instance.HideScan();
                return false;
            }
            waveAlpha *= brightness / 10.0f;
            return true;
        }

        private static bool ShouldFilter(EntityComponent component)
        {
            if (_filterEmptyContainers)
            {
                if (component is CharacterComponent characterComponent)
                    return TryGetLootCost(characterComponent, out int cost) && cost == 0;

                if (component.Entity is Chest chest)
                    return chest.lockLevel == 0 && chest.Inventory.Count == 0;
            }

            if (component is ItemComponent itemComponent)
            {
                EntityProto prototype = itemComponent.Entity.Prototype;
                if (!string.IsNullOrEmpty(prototype.m_Localization))
                    return _filterItems.Contains(prototype.Caption);
            }

            return false;
        }

        private static bool TryGetLootCost(CharacterComponent characterComponent, out int itemsCost)
        {
            if (!characterComponent.IsDead())
            {
                itemsCost = default;
                return false;
            }

            const string key = "Trudograd.NuclearEdition.PlayerSelection_ShowOutline.OnDeadLoot";
            if (!characterComponent.Character.HasKey(key))
            {
                characterComponent.Character.AddKey(key);
                bool fromCannibal = Game.World.Player.CharacterComponent.Character.CharProto.Stats.HasPerk(CharacterStats.Perk.Cannibal);
                characterComponent.OnDeadLoot(fromCannibal);
            }

            itemsCost = characterComponent.Character.GetItemsCost();
            return true;
        }

        private static bool IsScannerEquipped()
        {
            try
            {
                Character character = Game.World?.Player?.CharacterComponent?.Character;
                if (character == null) return false;

                Item main = null;
                if (character.MainItem != null && character.MainItemIndex >= 0 && character.MainItemIndex < character.MainItem.Length)
                    main = character.MainItem[character.MainItemIndex];

                if (main != null && main.Prototype is ScannerProto) return true;
                if (character.Belt != null && character.Belt.Prototype is ScannerProto) return true;
            }
            catch
            {
            }

            return false;
        }

        private static void ApplyScannerToggle()
        {
            if (_scannerEnabled) return;
            try
            {
                PlayerSelection selection = Game.World?.Player?.Selection;
                selection?.Reset();
            }
            catch
            {
            }
        }

        private static void HasScannerPostfix(ref bool __result)
        {
            if (!IsScannerEquipped())
            {
                _scannerEnabled = true;
                return;
            }

            if (!_scannerEnabled)
                __result = false;
        }

        private static void GetKeyDownPostfix(InputManager.Action __0, ref bool __result)
        {
            if (__0 != InputManager.Action.Highlight || !HighlightEnhancementsModule.ToggleInsteadOfHold.Value) return;

            if (IsScannerEquipped())
            {
                if (__result && _flipFrame != Time.frameCount)
                {
                    _flipFrame = Time.frameCount;
                    _scannerEnabled = !_scannerEnabled;
                    _state = false;
                    ApplyScannerToggle();
                    ShowToggleNotice(_scannerEnabled ? "扫描仪：开" : "扫描仪：关");
                    if (HighlightEnhancementsModule.VerboseLogging.Value)
                        SuitePlugin.Log.LogInfo("[扫描仪] Alt 切换：" + (_scannerEnabled ? "开" : "关"));
                }

                __result = false;
                return;
            }

            // 原方法每帧都会被调用，只有真正的按下帧 __result 才为 true
            if (!__result) return;

            // 同一帧内 Update 会多次查询，只翻转一次
            if (_flipFrame == Time.frameCount) return;

            _flipFrame = Time.frameCount;
            _state = !_state;
            ShowToggleNotice(_state ? "高亮显示：开" : "高亮显示：关");
            if (HighlightEnhancementsModule.VerboseLogging.Value)
                SuitePlugin.Log.LogInfo("[切换] 高亮 " + (_state ? "开" : "关"));
        }

        // ---------- 3) 开关为开时，让游戏以为 ALT 一直按着 ----------
        private static void GetKeyPostfix(InputManager.Action __0, ref bool __result)
        {
            if (__0 != InputManager.Action.Highlight || !HighlightEnhancementsModule.ToggleInsteadOfHold.Value) return;

            if (IsScannerEquipped())
            {
                // 装备扫描仪时 Alt 只控制扫描仪开关，不触发普通高亮。
                __result = false;
                return;
            }

            if (HighlightEnhancementsModule.ToggleInsteadOfHold.Value)
                __result = _state;
        }
    }
}
