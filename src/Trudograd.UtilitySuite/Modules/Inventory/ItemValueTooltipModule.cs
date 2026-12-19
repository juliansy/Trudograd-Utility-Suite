using System;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace Trudograd.UtilitySuite.Modules.InventorySystem
{
    /// <summary>Adds a value line (and optional unit price) to item tooltips.</summary>
    public sealed class ItemValueTooltipModule : SuiteModule
    {
        public override string Section => "Inventory.ItemValueTooltip";
        public override string DisplayName => "物品价值提示";

        internal static ConfigEntry<bool> ShowValueLine;
        internal static ConfigEntry<string> ValueLabel;
        internal static ConfigEntry<bool> ShowUnitPriceForStacks;
        internal static ConfigEntry<string> ValueLineColor;
        internal static ConfigEntry<bool> VerboseLogging;

        private static Item _currentItem;
        private static Item _pendingItem;
        private static FieldInfo _textField;
        private static PropertyInfo _slotItemProp;
        private static FieldInfo _langField;
        private static string _lang;
        private static string _rawLang;
        private static LangWords _words;
        private static float _langCheckedAt;

        private struct LangWords { public string Label, Unit, Currency; }

        public override void BindOptions(ConfigFile config)
        {
            ShowValueLine = config.Bind(Section, "ShowValueLine", true,
                "在物品说明末尾追加价值行。");
            ValueLabel = config.Bind(Section, "ValueLabel", "",
                "价值行前缀。留空 = 跟随游戏语言（中文「价值」/ English「Value」/ Русский「Стоимость」）。");
            ShowUnitPriceForStacks = config.Bind(Section, "ShowUnitPriceForStacks", true,
                "堆叠数量大于 1 时，额外显示单价与数量。");
            ValueLineColor = config.Bind(Section, "ValueLineColor", "#FFD54A",
                "价值行颜色（富文本 #RRGGBB）。留空 = 不染色。");
            VerboseLogging = config.Bind(Section, "VerboseLogging", false, "输出模块调试日志。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            int n = 0;
            n += PatchCapture(h) ? 1 : 0;
            n += PatchAppend(h) ? 1 : 0;
            n += PatchCompareHud(h) ? 1 : 0;
            EnsureLocalization();
            n += PatchLanguage(h) ? 1 : 0;
            SuitePlugin.Log.LogInfo("[Inventory.ItemValueTooltip] hooks=" + n
                + ", show=" + ShowValueLine.Value + ", color=" + ValueLineColor.Value);
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
            _currentItem = null;
            _pendingItem = null;
        }

        private static bool PatchCapture(Harmony h)
        {
            var t = AccessTools.TypeByName("InventoryHUD");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "ShowItemDesc" && x.GetParameters().Length == 1);
            if (m == null) { SuitePlugin.Log.LogWarning("[Inventory.ItemValueTooltip] InventoryHUD.ShowItemDesc not found"); return false; }
            var pf = typeof(ItemValueTooltipModule).GetMethod(nameof(CaptureItem), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static void CaptureItem(Item item) => _currentItem = item;

        private static bool PatchCompareHud(Harmony h)
        {
            var t = AccessTools.TypeByName("ItemInfoWithCompareHUD");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "ShowItemInfo" && x.GetParameters().Length == 7);
            if (m == null) { return false; }
            var pf = typeof(ItemValueTooltipModule).GetMethod(nameof(CaptureFromCompare), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static void CaptureFromCompare(object[] __args)
        {
            try
            {
                if (__args != null && __args.Length > 1 && __args[1] is Item it)
                {
                    _currentItem = it;
                    _pendingItem = it;
                }
            }
            catch { }
        }

        private static bool PatchAppend(Harmony h)
        {
            var t = AccessTools.TypeByName("ItemInfoHUD");
            if (t == null) { SuitePlugin.Log.LogWarning("[Inventory.ItemValueTooltip] ItemInfoHUD not found"); return false; }
            _textField = AccessTools.Field(t, "_text");
            var m = AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "ShowInfo" && x.GetParameters().Length == 9);
            if (m == null || _textField == null) { SuitePlugin.Log.LogWarning("[Inventory.ItemValueTooltip] ItemInfoHUD.ShowInfo not found"); return false; }
            var slotType = AccessTools.TypeByName("InventorySlot");
            if (slotType != null) _slotItemProp = AccessTools.Property(slotType, "Item");
            var pf = typeof(ItemValueTooltipModule).GetMethod(nameof(AppendCost), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, postfix: new HarmonyMethod(pf));
            return true;
        }

        private static Item ResolveItem(object[] __args)
        {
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
                if (!ShowValueLine.Value || __instance == null) return;
                var item = ResolveItem(__args);
                if (item == null) return;
                var text = _textField.GetValue(__instance) as UnityEngine.UI.Text;
                if (text == null || string.IsNullOrEmpty(text.text)) return;
                int cost = item.GetCost();
                int count = item.Count > 0 ? item.Count : 1;
                var w = Words();
                if (text.text.Contains(w.Label)) return;
                bool cjk = IsCjk(NormLang(RawLanguage()));
                string line = w.Label + (cjk ? "：" : ": ") + cost + " " + w.Currency;
                if (ShowUnitPriceForStacks.Value && count > 1)
                    line += cjk ? ("（" + w.Unit + " " + cost / count + " × " + count + "）")
                                : (" (" + w.Unit + " " + cost / count + " x " + count + ")");
                text.text = text.text + "\n" + Colorize(line, ValueLineColor.Value);
            }
            catch (Exception e)
            {
                if (VerboseLogging.Value) SuitePlugin.Log.LogWarning("[Inventory.ItemValueTooltip] append: " + e.Message);
            }
        }

        private static string Colorize(string s, string color)
        {
            if (string.IsNullOrEmpty(color)) return s;
            if (!color.StartsWith("#")) color = "#" + color;
            if (color.Length != 7) return s;
            return "<color=" + color + ">" + s + "</color>";
        }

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

        private static bool IsCjk(string lang) => lang == "zh";

        private static bool PatchLanguage(Harmony h)
        {
            var t = AccessTools.TypeByName("Localization");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "Setup" && x.GetParameters().Length == 2
                                     && x.GetParameters()[0].ParameterType == typeof(string));
            if (m == null) return false;
            var pf = typeof(ItemValueTooltipModule).GetMethod(nameof(OnLanguageSetup), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static void OnLanguageSetup(string lang)
        {
            _lang = lang;
            _rawLang = null;
            _words = default(LangWords);
        }

        private static LangWords Words()
        {
            if (UnityEngine.Time.unscaledTime - _langCheckedAt < 0.5f && _words.Label != null)
            {
                var cached = _words;
                if (!string.IsNullOrEmpty(ValueLabel.Value)) cached.Label = ValueLabel.Value;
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
            if (!string.IsNullOrEmpty(ValueLabel.Value)) w.Label = ValueLabel.Value;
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
