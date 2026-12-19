using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;

namespace PriceCheck
{
    [BepInPlugin("com.julian.pricecheck", "Price Check", "1.0.4")]
    public class Plugin : BaseUnityPlugin
    {
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static ConfigEntry<bool> ShowCost;
        internal static ConfigEntry<string> CostLabel;
        internal static ConfigEntry<bool> ShowUnitPrice;
        internal static ConfigEntry<string> CostColor;
        internal static ConfigEntry<bool> Verbose;

        private static Item _currentItem;
        private static FieldInfo _textField;
        private static PropertyInfo _slotItemProp;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            ShowCost = Config.Bind("Tooltip", "ShowCost", true,
                "在物品说明末尾追加价值行。");
            CostLabel = Config.Bind("Tooltip", "CostLabel", "",
                "价值行前缀。留空 = 跟随游戏语言（中文「价值」/ English「Value」/ Русский「Стоимость」）。");
            ShowUnitPrice = Config.Bind("Tooltip", "ShowUnitPrice", true,
                "堆叠数量大于 1 时，额外显示单价与数量。");
            CostColor = Config.Bind("Tooltip", "CostColor", "#FFD54A",
                "价值行颜色（富文本 #RRGGBB）。留空 = 不染色。金色 #FFD54A，美元绿 #85BB65。");
            Verbose = Config.Bind("Debug", "Verbose", false, "输出调试日志。");

            var h = new Harmony("com.julian.pricecheck");
            int n = 0;
            n += PatchCapture(h) ? 1 : 0;
            n += PatchAppend(h) ? 1 : 0;
            n += PatchCompareHud(h) ? 1 : 0;
            EnsureLocalization();
            PatchLanguage(h);

            Log.LogInfo("Price Check 1.0.4 loaded (show=" + ShowCost.Value
                        + ", color=" + CostColor.Value + ", hooks=" + n + ")");
        }

        // ---------- 入口：拿到当前物品 ----------

        private static bool PatchCapture(Harmony h)
        {
            var t = AccessTools.TypeByName("InventoryHUD");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "ShowItemDesc" && x.GetParameters().Length == 1);
            if (m == null) { Log.LogWarning("InventoryHUD.ShowItemDesc not found"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(CaptureItem), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static void CaptureItem(Item item)
        {
            _currentItem = item;
        }

        private static bool PatchCompareHud(Harmony h)
        {
            var t = AccessTools.TypeByName("ItemInfoWithCompareHUD");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "ShowItemInfo" && x.GetParameters().Length == 7);
            if (m == null) { if (Verbose.Value) Log.LogWarning("ItemInfoWithCompareHUD.ShowItemInfo not found"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(CaptureFromCompare), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static Item _pendingItem;

        private static void CaptureFromCompare(object[] __args)
        {
            try
            {
                if (__args != null && __args.Length > 1 && __args[1] is Item it)
                {
                    _currentItem = it;
                    _pendingItem = it;   // 紧随其后的 ShowInfo 就是这块面板的内容
                }
            }
            catch { }
        }

        // ---------- 追加文本 ----------

        private static bool PatchAppend(Harmony h)
        {
            var t = AccessTools.TypeByName("ItemInfoHUD");
            if (t == null) { Log.LogWarning("ItemInfoHUD not found"); return false; }

            _textField = AccessTools.Field(t, "_text");
            var m = AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "ShowInfo" && x.GetParameters().Length == 9);
            if (m == null || _textField == null) { Log.LogWarning("ItemInfoHUD.ShowInfo not found"); return false; }

            try
            {
                var slotType = AccessTools.TypeByName("InventorySlot");
                if (slotType != null) _slotItemProp = AccessTools.Property(slotType, "Item");
            }
            catch { }

            var pf = typeof(Plugin).GetMethod(nameof(AppendCost), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, postfix: new HarmonyMethod(pf));
            return true;
        }

        private static Item ResolveItem(object[] __args)
        {
            // 对比模式下 base / compare 两块面板传入的是同一个槽位，
            // 只有 ShowItemInfo 的参数能区分它们，所以优先用 _pendingItem。
            var pending = _pendingItem;
            _pendingItem = null;
            if (pending != null) return pending;

            try
            {
                if (__args != null && __args.Length > 0 && __args[0] != null && _slotItemProp != null)
                {
                    var it = _slotItemProp.GetValue(__args[0], null) as Item;
                    if (it != null) return it;
                }
            }
            catch { }
            return _currentItem;
        }

        private static void AppendCost(object __instance, object[] __args)
        {
            try
            {
                if (!ShowCost.Value || __instance == null) return;

                var item = ResolveItem(__args);
                if (item == null)
                {
                    if (Verbose.Value) Log.LogInfo("[item] unable to resolve");
                    return;
                }

                var text = _textField.GetValue(__instance) as UnityEngine.UI.Text;
                if (text == null || string.IsNullOrEmpty(text.text)) return;

                int cost = item.GetCost();
                int count = item.Count > 0 ? item.Count : 1;
                var w = Words();

                if (text.text.Contains(w.Label)) return;

                bool cjk = IsCjk(NormLang(RawLanguage()));
                string line = w.Label + (cjk ? "：" : ": ") + cost + " " + w.Currency;
                if (ShowUnitPrice.Value && count > 1)
                    line += cjk ? ("（" + w.Unit + " " + cost / count + " × " + count + "）")
                                : (" (" + w.Unit + " " + cost / count + " x " + count + ")");

                text.text = text.text + "\n" + Colorize(line, CostColor.Value);
                if (Verbose.Value) Log.LogInfo("[item] " + item.Prototype.name + " = " + cost + " x" + count);
            }
            catch (Exception e)
            {
                if (Verbose.Value) Log.LogWarning("[item] append failed: " + e.Message);
            }
        }

        private static string Colorize(string s, string color)
        {
            if (string.IsNullOrEmpty(color)) return s;
            if (!color.StartsWith("#")) color = "#" + color;
            if (color.Length != 7) return s;
            return "<color=" + color + ">" + s + "</color>";
        }

        // ---------- 本地化 ----------

        private struct LangWords { public string Label, Unit, Currency; }

        private static string _lang;
        private static string _rawLang;
        private static LangWords _words;
        private static FieldInfo _langField;

        private static void EnsureLocalization()
        {
            try
            {
                var t = AccessTools.TypeByName("Localization");
                _langField = t == null ? null : AccessTools.Field(t, "_lang");
            }
            catch { }
            Words();
        }

        // 直接读静态字段 _lang，并归一化语言名
        private static string RawLanguage()
        {
            try
            {
                if (_langField == null)
                {
                    var t = AccessTools.TypeByName("Localization");
                    _langField = t == null ? null : AccessTools.Field(t, "_lang");
                }
                var v = _langField?.GetValue(null) as string;
                if (!string.IsNullOrEmpty(v)) return v;
            }
            catch { }
            return _lang;
        }

        private static string NormLang(string raw)
        {
            var s = (raw ?? "").ToLowerInvariant();
            if (s.Contains("chinese") || s.StartsWith("zh")) return "zh";
            if (s.Contains("russian") || s.StartsWith("ru")) return "ru";
            if (s.Contains("german") || s.StartsWith("de")) return "de";
            if (s.Contains("french") || s.StartsWith("fr")) return "fr";
            if (s.Contains("spanish") || s.StartsWith("es")) return "es";
            if (s.Contains("polish") || s.StartsWith("pl")) return "pl";
            if (s.Contains("italian") || s.StartsWith("it")) return "it";
            if (s.Contains("portuguese") || s.Contains("brazilian") || s.StartsWith("pt")) return "pt";
            return "en";
        }

        private static bool IsCjk(string lang)
        {
            return lang == "zh";
        }

        private static bool PatchLanguage(Harmony h)
        {
            var t = AccessTools.TypeByName("Localization");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "Setup" && x.GetParameters().Length == 2
                                     && x.GetParameters()[0].ParameterType == typeof(string));
            if (m == null) { if (Verbose.Value) Log.LogWarning("Localization.Setup not found"); return false; }

            var pf = typeof(Plugin).GetMethod(nameof(OnLanguageSetup), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static void OnLanguageSetup(string lang)
        {
            _lang = lang;
            _rawLang = null;
            _words = default(LangWords);
            if (Verbose.Value) Log.LogInfo("[lang] " + lang);
        }

        private static float _langCheckedAt;

        private static LangWords Words()
        {
            // 悬浮时 ShowInfo 每帧都会调用，反射读语言限制为每 0.5 秒一次
            if (UnityEngine.Time.unscaledTime - _langCheckedAt < 0.5f && _words.Label != null)
            {
                var cached = _words;
                if (!string.IsNullOrEmpty(CostLabel.Value)) cached.Label = CostLabel.Value;
                return cached;
            }
            _langCheckedAt = UnityEngine.Time.unscaledTime;

            var raw = RawLanguage();
            if (_words.Label == null || _rawLang != raw)
            {
                _rawLang = raw;
                _words = WordsFor(NormLang(raw));
            }
            var w = _words;
            if (!string.IsNullOrEmpty(CostLabel.Value)) w.Label = CostLabel.Value;
            return w;
        }

        private static LangWords WordsFor(string lang)
        {
            var s = (lang ?? "").ToLowerInvariant();
            if (s.StartsWith("ru")) return new LangWords { Label = "Стоимость", Unit = "за шт.", Currency = "руб." };
            if (s.StartsWith("en")) return new LangWords { Label = "Value", Unit = "each", Currency = "rub." };
            if (s.StartsWith("de")) return new LangWords { Label = "Wert", Unit = "je", Currency = "Rub." };
            if (s.StartsWith("fr")) return new LangWords { Label = "Valeur", Unit = "l'unité", Currency = "roub." };
            if (s.StartsWith("es")) return new LangWords { Label = "Valor", Unit = "c/u", Currency = "rublos" };
            if (s.StartsWith("pl")) return new LangWords { Label = "Wartość", Unit = "za szt.", Currency = "rub." };
            if (s.StartsWith("it")) return new LangWords { Label = "Valore", Unit = "cad.", Currency = "rub." };
            if (s.StartsWith("pt")) return new LangWords { Label = "Valor", Unit = "cada", Currency = "rublos" };
            return new LangWords { Label = "价值", Unit = "单价", Currency = "卢布" };
        }
    }
}




