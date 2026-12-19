using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StatusTimer
{
    [BepInPlugin(Guid, "Status Timer", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.julian.statustimer";
        public const string Version = "1.2.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enable;
        internal static ConfigEntry<KeyCode> ExtendKey;
        internal static ConfigEntry<KeyCode> ShortenKey;
        internal static ConfigEntry<int> StepMinutes;
        internal static ConfigEntry<int> MaxMultiplier;
        internal static ConfigEntry<bool> Verbose;

        private static Type _hudType;
        private static FieldInfo _hoverField;
        private static FieldInfo _hoverTagField;
        private static FieldInfo _statusDataField;
        private static MethodInfo _invalidate;
        private static FieldInfo _locDict;
        private static int _hooks;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            Enable = Config.Bind("Main", "Enable", true, "启用状态时长调整。");
            ExtendKey = Config.Bind("Main", "ExtendKey", KeyCode.PageUp,
                "鼠标点状态图标时按住此键 → 延长持续时间。");
            ShortenKey = Config.Bind("Main", "ShortenKey", KeyCode.PageDown,
                "鼠标点状态图标时按住此键 → 缩短持续时间。");
            MaxMultiplier = Config.Bind("Main", "MaxMultiplier", 2,
                new ConfigDescription("Effect 类状态允许延长到的“原版时长 × 本倍数”。1 = 不改原版上限；2 = 与原版双倍技能相当。",
                    new AcceptableValueRange<int>(1, 100)));
            StepMinutes = Config.Bind("Main", "StepMinutes", 60,
                new ConfigDescription("每次调整的分钟数。", new AcceptableValueRange<int>(1, 1440)));
            Verbose = Config.Bind("Debug", "Verbose", false, "输出调试日志。");

            try
            {
                _hudType = AccessTools.TypeByName("StatusHUD");
                if (_hudType == null) { Log.LogError("StatusHUD not found"); return; }

                _hoverField = AccessTools.Field(_hudType, "hoverObject_idx");
                _hoverTagField = AccessTools.Field(_hudType, "hoverObject_tag");
                _statusDataField = AccessTools.Field(_hudType, "statusData");
                _invalidate = AccessTools.Method(_hudType, "Invalidate");

                var locType = AccessTools.TypeByName("Localization");
                _locDict = locType == null ? null : AccessTools.Field(locType, "m_DataBase");

                var harmony = new Harmony(Guid);
                var mDown = AccessTools.GetDeclaredMethods(_hudType).FirstOrDefault(x => x.Name == "OnPointerDown");
                var pf = typeof(Plugin).GetMethod(nameof(BeforeClick), BindingFlags.Static | BindingFlags.NonPublic);
                if (mDown != null && pf != null)
                {
                    harmony.Patch(mDown, prefix: new HarmonyMethod(pf));
                    _hooks++;
                }

                Log.LogInfo("Status Timer " + Version + " loaded (hooks=" + _hooks + ")");
            }
            catch (Exception e)
            {
                Log.LogError("patch failed: " + e);
            }
        }

        private static string Localize(string key)
        {
            if (_locDict == null) return null;
            var dict = _locDict.GetValue(null) as Dictionary<string, string>;
            if (dict != null && dict.TryGetValue(key.ToLowerInvariant(), out var v)) return v;
            return null;
        }

        private static bool BeforeClick(object __instance, BaseEventData e)
        {
            if (!Enable.Value) return true;

            bool extend = ExtendKey.Value != KeyCode.None && Input.GetKey(ExtendKey.Value);
            bool shorten = ShortenKey.Value != KeyCode.None && Input.GetKey(ShortenKey.Value);
            if (!extend && !shorten) return true;

            try
            {
                var idx = (int)_hoverField.GetValue(__instance);
                if (idx < 0) return true;

                // 悬停时 OnPointerEnter 已经把 StatusItem.description 保存到 hoverObject_tag
                var hint = _hoverTagField?.GetValue(__instance) as string;
                if (Verbose.Value) Log.LogInfo("[状态] idx=" + idx + " hover=" + hint);

                if (string.IsNullOrEmpty(hint))
                {
                    var arr = _statusDataField.GetValue(__instance) as Array;
                    if (arr == null || idx >= arr.Length) return true;
                    var data = arr.GetValue(idx);
                    hint = data.GetType().GetField("hint")?.GetValue(data) as string;
                }
                if (string.IsNullOrEmpty(hint)) return true;

                var character = Game.World?.Player?.CharacterComponent?.Character;
                if (character == null) return true;

                var type = ResolveConditionType(hint);
                if (type == null)
                {
                    // 不是 Condition → 可能是 Effect（食物/药物/活力充盈等）
                    if (TryAdjustEffect(__instance, character, hint, extend)) { _invalidate?.Invoke(__instance, null); return false; }
                    if (Verbose.Value) Log.LogInfo("[状态] 未识别：" + hint);
                    return true;
                }
                var typeValue = Convert.ToInt32(type);

                var conditions = character.Conditions;
                if (conditions == null) return true;

                var ci = typeValue;
                if (ci < 0 || ci >= conditions.Length) return true;

                var cond = conditions[ci];
                if (cond == null) return true;

                var field = FindProcessTime(cond.GetType());
                if (field == null)
                {
                    if (Verbose.Value) Log.LogInfo("[状态] " + type + " 没有 _processTime 字段");
                    return true;
                }

                var delta = (long)StepMinutes.Value * 60000L * (extend ? 1 : -1);
                var before = (long)field.GetValue(cond);
                field.SetValue(cond, before + delta);

                if (Verbose.Value)
                    Log.LogInfo($"[状态] {type} 偏移 {before} → {before + delta} ms（{(extend ? "+" : "-")}{StepMinutes.Value} 分）");

                _invalidate?.Invoke(__instance, null);
                return false;   // 吞掉点击，不弹出说明
            }
            catch (Exception ex)
            {
                if (Verbose.Value) Log.LogWarning("adjust failed: " + ex.Message);
                return true;
            }
        }

        // ---------- Effect 类状态（活力充盈、食物/药物加成等） ----------

        // 按原型记录原始 _duration，并把修正器时长乘以倍数（同原型的其他实例也会一起变长）
        private static readonly Dictionary<object, int[]> _protoOriginal = new Dictionary<object, int[]>();

        private static void EnsureProtoScale(object proto, int multiplier)
        {
            try
            {
                var modsField = AccessTools.Field(proto.GetType(), "_modifiers");
                var mods = modsField?.GetValue(proto) as Array;
                if (mods == null) return;

                var durField = AccessTools.Field(mods.GetType().GetElementType(), "_duration");
                if (durField == null) return;

                if (!_protoOriginal.TryGetValue(proto, out var originals))
                {
                    originals = new int[mods.Length];
                    for (int i = 0; i < mods.Length; i++)
                        originals[i] = (int)durField.GetValue(mods.GetValue(i));
                    _protoOriginal[proto] = originals;
                }

                for (int i = 0; i < mods.Length; i++)
                {
                    var m = mods.GetValue(i);
                    if (m == null) continue;
                    var scaled = (int)Math.Min(int.MaxValue, (long)originals[i] * multiplier);
                    if ((int)durField.GetValue(m) != scaled) durField.SetValue(m, scaled);
                }

                if (Verbose.Value) Log.LogInfo("[状态] 原型时长已按 ×" + multiplier + " 缩放");
            }
            catch (Exception e)
            {
                if (Verbose.Value) Log.LogWarning("proto scale failed: " + e.Message);
            }
        }

        private static bool TryAdjustEffect(object hud, Character character, string hint, bool extend)
        {
            try
            {
                var effects = character.Effects;
                if (effects == null) return false;

                var hudType = hud.GetType();
                var dataArr = _statusDataField.GetValue(hud) as Array;
                if (dataArr == null) return false;

                for (int i = 0; i < dataArr.Length; i++)
                {
                    var data = dataArr.GetValue(i);
                    var dt = data.GetType();
                    var altName = dt.GetField("altName")?.GetValue(data) as string;
                    if (string.IsNullOrEmpty(altName)) continue;

                    var hintKey = dt.GetField("hint")?.GetValue(data) as string;
                    var hintText = string.IsNullOrEmpty(hintKey) ? null : Localize(hintKey);
                    if (hintText == null) hintText = hintKey;   // 有些可能直接存译文

                    if (!string.Equals((hintText ?? "").Trim(), hint.Trim(), StringComparison.OrdinalIgnoreCase)) continue;

                    foreach (var obj in effects)
                    {
                        var eff = obj;
                        if (eff == null) continue;

                        var proto = eff.GetType().GetField("_proto", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(eff);
                        if (proto == null) continue;

                        var iconRef = proto.GetType().GetField("Icon")?.GetValue(proto);
                        if (iconRef == null) continue;
                        var getMethod = AccessTools.Method(iconRef.GetType(), "Get");
                        var sprite = getMethod?.Invoke(iconRef, null) as UnityEngine.Object;
                        if (sprite == null || sprite.name != altName) continue;

                        var active = (bool?)AccessTools.Property(eff.GetType(), "Active")?.GetValue(eff, null) ?? false;
                        if (!active) continue;

                        var field = FindProcessTime(eff.GetType());
                        if (field == null) continue;

                        var delta = (long)StepMinutes.Value * 60000L * (extend ? 1 : -1);
                        var before = (long)field.GetValue(eff);
                        var target = before + delta;

                        if (extend)
                        {
                            // Effect.IsActive 要求 now >= _processTime + Delay，
                            // 把 _processTime 推到未来会让整个效果失效（图标消失）。
                            // 想超过原版 Duration，就把原型上每个修正器的时长乘以 MaxMultiplier。
                            var now = Game.World?.worldTime?.Time ?? 0L;
                            if (target > now && MaxMultiplier.Value > 1)
                            {
                                EnsureProtoScale(proto, MaxMultiplier.Value);
                                target = now;
                            }
                            if (target > now) target = now;
                        }

                        if (target == before)
                        {
                            if (Verbose.Value) Log.LogInfo("[状态] Effect " + altName + " 已达时长上限");
                            return true;
                        }

                        field.SetValue(eff, target);

                        if (Verbose.Value)
                            Log.LogInfo($"[状态] Effect {altName} 偏移 {before} → {target} ms（{(extend ? "+" : "-")}{StepMinutes.Value} 分）");
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                if (Verbose.Value) Log.LogWarning("effect adjust failed: " + ex.Message);
            }
            return false;
        }

        private static object ResolveConditionType(string hint)
        {
            var t = ResolveConditionTypeCore(hint);
            return t == null ? null : Enum.ToObject(t.GetType(), t);
        }

        private static object ResolveConditionTypeCore(string hint)
        {
            var enumType = AccessTools.TypeByName("ConditionType");
            if (enumType == null) return null;

            foreach (var name in Enum.GetNames(enumType))
            {
                if (name == "Count") continue;
                var text = Localize("condition." + name.ToLowerInvariant() + "_hint");
                if (text != null && string.Equals(text.Trim(), hint.Trim(), StringComparison.OrdinalIgnoreCase))
                    return Enum.Parse(enumType, name);
            }
            return null;
        }

        private static FieldInfo FindProcessTime(Type type)
        {
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
            {
                var f = t.GetField("_processTime", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f;
            }
            return null;
        }
    }
}






