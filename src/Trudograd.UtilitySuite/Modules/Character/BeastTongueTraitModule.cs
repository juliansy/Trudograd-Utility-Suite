using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Trudograd.UtilitySuite.Modules.CharacterProgression
{
    /// <summary>Makes the Beast Tongue potion effect permanent and shows it as a trait.</summary>
    public sealed class BeastTongueTraitModule : SuiteModule
    {
        public override string Section => "Character.PermanentBeastTongue";
        public override string DisplayName => "兽语者永久特质";

        internal static ConfigEntry<bool> Permanent;
        internal static ConfigEntry<bool> HideStatusIcon;
        internal static ConfigEntry<string> TraitTitle;
        internal static ConfigEntry<string> TraitDesc;
        internal static ConfigEntry<bool> Verbose;
        internal static ConfigEntry<bool> LogToChat;
        internal static ConfigEntry<string> ChatLine;

        private const long FAR_FUTURE_MS = 3153600000000L;
        private const int FAKE_PERK_ID = 268;
        private static readonly string TitleKey = "perks." + FAKE_PERK_ID;
        private static readonly string DescKey = "perks." + FAKE_PERK_ID + "_info";

        private static MethodInfo _addPerk, _hasPerk, _initMethod, _localizeMethod;
        private static object _perkEnumValue, _locInstance;
        private static FieldInfo _charProtoField, _statsField, _zooIconField, _iconSpriteField,
                                 _processTimeField, _perkTypeField, _textValueField;
        private static Sprite _zooSprite;
        private static string _lang = "en";
        private static object _effectTarget;

        public override void BindOptions(ConfigFile config)
        {
            Permanent = config.Bind(Section, "KeepPermanently", true, "「兽语者」永久生效，不随时间消失。");
            HideStatusIcon = config.Bind(Section, "HideStatusBarIcon", true, "隐藏右下角状态栏的「兽语者」图标（只在特质栏显示）。");
            TraitTitle = config.Bind(Section, "CustomTraitTitle", "", "自定义特质名称。留空 = 使用游戏原文（自动跟随语言）。");
            TraitDesc = config.Bind(Section, "CustomTraitDescription", "", "自定义特质说明。留空 = 跟随游戏语言。");
            LogToChat = config.Bind(Section, "ShowFlavorLineInLog", true, "喝下药剂时在左下角日志屏打印一行拟声词。");
            ChatLine = config.Bind(Section, "CustomFlavorLine", "", "自定义日志文本。留空 = 跟随游戏语言（哼唧、渣渣、嘶嘶…）。");
            Verbose = config.Bind(Section, "VerboseLogging", false, "输出模块调试日志。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            int n = 0;
            n += PatchEffectApply(h) ? 1 : 0;
            n += PatchBulk(h) ? 1 : 0;
            n += PatchReset(h) ? 1 : 0;
            n += PatchStatusIcon(h) ? 1 : 0;
            n += PatchLocalize(h) ? 1 : 0;
            n += PatchPerkRow(h) ? 1 : 0;
            SuitePlugin.Log.LogInfo("[Character.PermanentBeastTongue] loaded (permanent=" + Permanent.Value
                + ", hideIcon=" + HideStatusIcon.Value + ", hooks=" + n + ")");
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
            _effectTarget = null;
        }
        // ---------- 记录“效果施加给了谁” ----------

        private static bool PatchEffectApply(Harmony h)
        {
            var t = AccessTools.TypeByName("Effect");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "Apply" && x.GetParameters().Length == 2);
            if (m == null) { SuitePlugin.Log.LogWarning("Effect.Apply not found"); return false; }

            var pf = typeof(BeastTongueTraitModule).GetMethod(nameof(BeforeEffectApply), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static void BeforeEffectApply(object[] __args)
        {
            try
            {
                if (__args != null && __args.Length > 0) _effectTarget = __args[0];
            }
            catch { }
        }
        // ---------- 1. 喝药：计时推到百年后 + 写入展示用特质 ----------

        private static bool PatchBulk(Harmony h)
        {
            var t = AccessTools.TypeByName("ZooMan");
            if (t == null) { SuitePlugin.Log.LogWarning("ZooMan not found"); return false; }

            _processTimeField = AccessTools.Field(t, "_processTime");
            var m = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "Bulk");
            if (m == null || _processTimeField == null) { SuitePlugin.Log.LogWarning("ZooMan.Bulk not found"); return false; }

            var pf = typeof(BeastTongueTraitModule).GetMethod(nameof(AfterBulk), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, postfix: new HarmonyMethod(pf));
            return true;
        }

        private static void AfterBulk(object __instance)
        {
            try
            {
                if (Permanent.Value && __instance != null && _processTimeField != null)
                    _processTimeField.SetValue(__instance, Now() + FAR_FUTURE_MS);

                EnsureTrait(__instance);
                WriteChatLine();
            }
            catch (Exception e)
            {
                if (Verbose.Value) SuitePlugin.Log.LogWarning("[兽语者] 处理失败：" + e.Message);
            }
        }

        private static bool PatchReset(Harmony h)
        {
            var t = AccessTools.TypeByName("ZooMan");
            var m = t == null ? null : AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "Reset");
            if (m == null) return false;

            var pf = typeof(BeastTongueTraitModule).GetMethod(nameof(BeforeReset), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static bool BeforeReset()
        {
            return !Permanent.Value;
        }

        // ---------- 2. 隐藏状态栏图标 ----------

        private static bool PatchStatusIcon(Harmony h)
        {
            var t = AccessTools.TypeByName("StatusHUD");
            if (t == null) return false;

            _zooIconField = AccessTools.Field(t, "ZooManIcon");
            var m = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "AddItem");
            if (m == null || _zooIconField == null) return false;

            var pf = typeof(BeastTongueTraitModule).GetMethod(nameof(BeforeAddItem), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, prefix: new HarmonyMethod(pf));
            return true;
        }

        private static bool BeforeAddItem(object __instance, object[] __args)
        {
            try
            {
                if (!HideStatusIcon.Value || __args == null || __args.Length == 0) return true;

                var sprite = __args[0] as Sprite;
                if (sprite == null) return true;

                var zoo = ZooSprite(__instance);
                return zoo == null || zoo != sprite;
            }
            catch { return true; }
        }

        private static Sprite ZooSprite(object instance)
        {
            try
            {
                if (_zooSprite != null) return _zooSprite;
                var boxed = _zooIconField.GetValue(instance);
                if (boxed == null) return null;
                _iconSpriteField = _iconSpriteField ?? AccessTools.Field(boxed.GetType(), "icon");
                _zooSprite = _iconSpriteField?.GetValue(boxed) as Sprite;
                return _zooSprite;
            }
            catch { return null; }
        }

        // ---------- 3. 文本 ----------

        private static bool PatchLocalize(Harmony h)
        {
            var t = AccessTools.TypeByName("Localization");
            if (t == null) { SuitePlugin.Log.LogWarning("Localization not found"); return false; }

            _localizeMethod = AccessTools.GetDeclaredMethods(t)
                .FirstOrDefault(x => x.Name == "Localize" && x.GetParameters().Length == 1
                                     && x.GetParameters()[0].ParameterType == typeof(string));
            if (_localizeMethod == null) { SuitePlugin.Log.LogWarning("Localization.Localize not found"); return false; }

            var setup = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "Setup");
            if (setup != null)
            {
                var pfx = typeof(BeastTongueTraitModule).GetMethod(nameof(OnSetup), BindingFlags.Static | BindingFlags.NonPublic);
                h.Patch(setup, postfix: new HarmonyMethod(pfx));
            }

            var load = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "LoadStrings");
            if (load != null)
            {
                var plf = typeof(BeastTongueTraitModule).GetMethod(nameof(OnLoadStrings), BindingFlags.Static | BindingFlags.NonPublic);
                h.Patch(load, postfix: new HarmonyMethod(plf));
            }
            return true;
        }

        private static void OnLoadStrings()
        {
            OnSetup(_locInstance, null);
        }

        private static void OnSetup(object __instance, string lang)
        {
            _locInstance = __instance;
            _titleCached = null;
            _descCached = null;
            _cachedLang = null;
            _textDirty = true;
            InjectText();

            try
            {
                var f = AccessTools.Field(_localizeMethod.DeclaringType, "_lang");
                var v = f?.GetValue(null) as string;
                if (!string.IsNullOrEmpty(v)) _lang = v;
                else if (!string.IsNullOrEmpty(lang)) _lang = lang;
            }
            catch
            {
                if (!string.IsNullOrEmpty(lang)) _lang = lang;
            }
        }

        private static string _cachedLang;
        private static string _titleCached;
        private static string _descCached;
        private static bool _textDirty = true;

        // 语言名可能是 "Chinese"/"zh"/"Schinese" 等，统一成前缀
        private static string NormLang()
        {
            var raw = _lang;
            try
            {
                var f = AccessTools.Field(_localizeMethod?.DeclaringType, "_lang");
                var v = f?.GetValue(null) as string;
                if (!string.IsNullOrEmpty(v)) raw = v;
            }
            catch { }

            if (string.IsNullOrEmpty(raw)) return "en";
            if (_cachedLang == raw) return raw;

            var s = raw.ToLowerInvariant();
            if (s.Contains("chinese") || s.StartsWith("zh") || s.Contains("schinese")) return "zh";
            if (s.Contains("russian") || s.StartsWith("ru")) return "ru";
            if (s.Contains("german") || s.StartsWith("de")) return "de";
            if (s.Contains("french") || s.StartsWith("fr")) return "fr";
            if (s.Contains("spanish") || s.StartsWith("es")) return "es";
            if (s.Contains("polish") || s.StartsWith("pl")) return "pl";
            if (s.Contains("italian") || s.StartsWith("it")) return "it";
            if (s.Contains("portuguese") || s.Contains("brazilian") || s.StartsWith("pt")) return "pt";
            return "en";
        }

        // 把文案直接写进游戏的静态本地化字典，彻底不挂热路径
        private static void InjectText()
        {
            try
            {
                var t = _localizeMethod?.DeclaringType;
                if (t == null) return;

                var dict = AccessTools.Field(t, "m_DataBase")?.GetValue(null)
                           as System.Collections.Generic.Dictionary<string, string>;
                if (dict == null) return;

                string title = null;
                if (dict.TryGetValue("zooman", out var zoo) && !string.IsNullOrEmpty(zoo)) title = zoo;
                if (string.IsNullOrEmpty(title)) title = WordsFor(NormLang()).Title;

                dict[TitleKey] = title;
                dict[DescKey] = DescText();

                _titleCached = title;
                _textDirty = false;
                if (Verbose.Value) SuitePlugin.Log.LogInfo("[兽语者] 已注入文案: " + title);
            }
            catch (Exception e)
            {
                if (Verbose.Value) SuitePlugin.Log.LogWarning("[兽语者] 注入失败：" + e.Message);
            }
        }

        private static string TitleText()
        {
            if (!string.IsNullOrEmpty(TraitTitle.Value)) return TraitTitle.Value;
            if (!_textDirty && _titleCached != null) return _titleCached;

            var lang = NormLang();
            if (_titleCached != null && _cachedLang == lang) return _titleCached;

            string title = null;

            // 直接读游戏本地化字典里的 zooman 条目（与原文完全一致）
            try
            {
                var t = _localizeMethod?.DeclaringType;
                var dict = AccessTools.Field(t, "m_Texts")?.GetValue(null) as System.Collections.Generic.Dictionary<string, string>;
                if (dict != null && dict.TryGetValue("zooman", out var v1) && !string.IsNullOrEmpty(v1) && v1 != "zooman")
                    title = v1;
                else
                {
                    dict = AccessTools.Field(t, "m_DataBase")?.GetValue(null) as System.Collections.Generic.Dictionary<string, string>;
                    if (dict != null && dict.TryGetValue("zooman", out var v2) && !string.IsNullOrEmpty(v2) && v2 != "zooman")
                        title = v2;
                }
            }
            catch { }

            if (string.IsNullOrEmpty(title)) title = WordsFor(lang).Title;

            _cachedLang = lang;
            _titleCached = title;
            _textDirty = false;
            return title;
        }

        private static string DescText()
        {
            if (!string.IsNullOrEmpty(TraitDesc.Value)) return TraitDesc.Value;
            if (!_textDirty && _descCached != null) return _descCached;
            _descCached = WordsFor(NormLang()).Desc;
            return _descCached;
        }

        private struct LangText { public string Title, Desc, Chat; }

        private static LangText WordsFor(string lang)
        {
            var s = (lang ?? "").ToLowerInvariant();
            if (s.StartsWith("zh")) return new LangText
            {
                Title = "兽语者",
                Desc = "不知怎么的，在你喝下那瓶药水后，哼唧、渣渣、嘶嘶从你嘴里冒了出来。",
                Chat = "哼唧、渣渣、嘶嘶……"
            };
            if (s.StartsWith("ru")) return new LangText
            {
                Title = "Звериный язык",
                Desc = "Не пойми отчего, но после той склянки изо рта у тебя полезло: хрю, чирик, шшш.",
                Chat = "Хрю, чирик, шшш…"
            };
            if (s.StartsWith("de")) return new LangText
            {
                Title = "Tiersprache",
                Desc = "Wie auch immer — nach dem Trank kamen Grunzen, Zwitschern und Zischen aus deinem Mund.",
                Chat = "Grunz, zwitscher, zisch…"
            };
            if (s.StartsWith("fr")) return new LangText
            {
                Title = "Langue des bêtes",
                Desc = "Va savoir pourquoi, après avoir bu cette potion, des grognements, des pépiements et des sifflements te sont sortis de la bouche.",
                Chat = "Groin, pépiement, sifflement…"
            };
            if (s.StartsWith("es")) return new LangText
            {
                Title = "Lengua de las bestias",
                Desc = "Vaya usted a saber por qué, tras beberte esa poción, empezaron a salirte de la boca gruñidos, gorjeos y siseos.",
                Chat = "Gruñido, gorjeo, siseo…"
            };
            if (s.StartsWith("pl")) return new LangText
            {
                Title = "Mowa zwierząt",
                Desc = "Nie wiadomo jak, ale po wypiciu tej mikstury z ust zaczęło ci się wydobywać: chrum, ćwir, syk.",
                Chat = "Chrum, ćwir, syk…"
            };
            if (s.StartsWith("it")) return new LangText
            {
                Title = "Lingua delle bestie",
                Desc = "Chissà come, dopo aver bevuto quella pozione, dalla tua bocca hanno iniziato a uscire grugniti, cinguettii e sibili.",
                Chat = "Grugnito, cinguettio, sibilo…"
            };
            if (s.StartsWith("pt")) return new LangText
            {
                Title = "Língua das feras",
                Desc = "Sei lá por quê, depois de beber aquela poção, grunhidos, chilreios e sibilos começaram a sair da sua boca.",
                Chat = "Grunhido, chilreio, sibilo…"
            };
            return new LangText
            {
                Title = "Beast Tongue",
                Desc = "Somehow, after you drank that potion, oinks, chirps and hisses started spilling out of your mouth.",
                Chat = "Oink, chirp, hiss…"
            };
        }

        // ---------- 4. 借一条预制行 ----------

        // ---------- 日志屏拟声词 ----------

        private static void WriteChatLine()
        {
            try
            {
                if (!LogToChat.Value) return;

                var gameType = AccessTools.TypeByName("Game");
                var world = AccessTools.Field(gameType, "World")?.GetValue(null);
                if (world == null) return;

                var hud = AccessTools.Property(gameType, "HUD")?.GetValue(world, null);
                if (hud == null) return;

                var logField = AccessTools.Field(hud.GetType(), "Log");
                var gameLog = logField?.GetValue(hud);
                if (gameLog == null) return;

                var logMethod = AccessTools.GetDeclaredMethods(gameLog.GetType())
                    .FirstOrDefault(x => x.Name == "Log" && x.GetParameters().Length == 1
                                         && x.GetParameters()[0].ParameterType == typeof(string));
                if (logMethod == null) return;

                logMethod.Invoke(gameLog, new object[] { string.IsNullOrEmpty(ChatLine.Value) ? WordsFor(NormLang()).Chat : ChatLine.Value });
            }
            catch (Exception e)
            {
                if (Verbose.Value) SuitePlugin.Log.LogWarning("[chat] " + e.Message);
            }
        }
        private static bool PatchPerkRow(Harmony h)
        {
            var t = AccessTools.TypeByName("PerkHUD");
            if (t == null) { SuitePlugin.Log.LogWarning("PerkHUD not found"); return false; }

            _perkTypeField = AccessTools.Field(t, "perkType");
            _textValueField = AccessTools.Field(t, "textValue");
            _initMethod = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "Init");
            var m = AccessTools.GetDeclaredMethods(t).FirstOrDefault(x => x.Name == "Start");
            if (m == null || _perkTypeField == null) { SuitePlugin.Log.LogWarning("PerkHUD.Start not found"); return false; }

            var pf = typeof(BeastTongueTraitModule).GetMethod(nameof(AfterPerkRowStart), BindingFlags.Static | BindingFlags.NonPublic);
            h.Patch(m, postfix: new HarmonyMethod(pf));
            return true;
        }

        private static void AfterPerkRowStart(object __instance)
        {
            try
            {
                if (__instance == null) return;

                var comp = __instance as Component;
                if (comp == null || comp.transform.parent == null) return;

                var parent = comp.transform.parent;

                // 每个“角色属性面板”都是独立的一份预制，所以按父节点分别补一条
                foreach (Transform child in parent)
                {
                    if (child != null && child.name == "PerkRow_BeastTongue") return;
                }

                var clone = UnityEngine.Object.Instantiate(comp.gameObject, parent);
                clone.name = "PerkRow_BeastTongue";

                var hud = clone.GetComponent(comp.GetType());
                if (hud == null) return;

                _perkTypeField.SetValue(hud, Enum.ToObject(_perkTypeField.FieldType, FAKE_PERK_ID));
                _initMethod?.Invoke(hud, null);
                if (Verbose.Value) SuitePlugin.Log.LogInfo("[兽语者] 为面板 " + parent.name + " 克隆特质行");
            }
            catch (Exception e)
            {
                if (Verbose.Value) SuitePlugin.Log.LogWarning("[兽语者] 克隆行失败：" + e.Message);
            }
        }
        // ---------- 写特质 ----------

        private static object PlayerZooMan()
        {
            try
            {
                var gameType = AccessTools.TypeByName("Game");
                var world = AccessTools.Field(gameType, "World")?.GetValue(null);
                if (world == null) return null;
                var playerControl = AccessTools.Property(gameType, "Player")?.GetValue(world, null);
                if (playerControl == null) return null;
                var comp = AccessTools.Property(playerControl.GetType(), "CharacterComponent")?.GetValue(playerControl, null);
                if (comp == null) return null;
                var character = AccessTools.Property(comp.GetType(), "Character")?.GetValue(comp, null);
                var prop = character == null ? null : AccessTools.Property(character.GetType(), "ZooMan");
                return prop?.GetValue(character, null);
            }
            catch { return null; }
        }
        private static object PlayerProtoStats()
        {
            try
            {
                var gameType = AccessTools.TypeByName("Game");
                var world = AccessTools.Field(gameType, "World")?.GetValue(null);
                if (world == null) return null;

                var playerControl = AccessTools.Property(gameType, "Player")?.GetValue(world, null);
                if (playerControl == null) return null;

                var comp = AccessTools.Property(playerControl.GetType(), "CharacterComponent")?.GetValue(playerControl, null);
                if (comp == null) return null;

                var character = AccessTools.Property(comp.GetType(), "Character")?.GetValue(comp, null);
                if (character == null) return null;

                _charProtoField = _charProtoField ?? AccessTools.Field(character.GetType(), "_charProto");
                var proto = _charProtoField?.GetValue(character);
                if (proto == null) return null;

                _statsField = _statsField ?? AccessTools.Field(proto.GetType(), "Stats");
                return _statsField?.GetValue(proto);
            }
            catch { return null; }
        }

        // 用 Effect.Apply 的目标角色来确定“谁喝了药 / 谁获得效果”
        private static object OwnerStats(object zooInstance)
        {
            try
            {
                var comp = _effectTarget;
                if (comp == null) return null;

                var charProp = AccessTools.Property(comp.GetType(), "Character");
                var character = charProp?.GetValue(comp, null);
                if (character == null) return null;

                if (Verbose.Value) SuitePlugin.Log.LogInfo("[兽语者] 目标角色: " + (character as UnityEngine.Object)?.name);

                // 校验：这个角色身上的 ZooMan 是否就是刚生效的那个
                var zooProp = AccessTools.Property(character.GetType(), "ZooMan");
                if (zooProp != null)
                {
                    var z = zooProp.GetValue(character, null);
                    if (!ReferenceEquals(z, zooInstance) && Verbose.Value)
                        SuitePlugin.Log.LogInfo("[兽语者] 提示：ZooMan 与目标角色不完全一致，仍按目标角色写入");
                }

                var protoField = AccessTools.Field(character.GetType(), "_charProto");
                var proto = protoField?.GetValue(character);
                if (proto == null) return null;

                var statsField = AccessTools.Field(proto.GetType(), "Stats");
                return statsField?.GetValue(proto);
            }
            catch (Exception e)
            {
                if (Verbose.Value) SuitePlugin.Log.LogWarning("[兽语者] 定位角色失败：" + e.Message);
                return null;
            }
        }
        private static void EnsureTrait(object zoo = null)
        {
            var ownerStats = OwnerStats(zoo);
            if (Verbose.Value) SuitePlugin.Log.LogInfo("[兽语者] 反查主人: " + (ownerStats == null ? "失败" : "成功"));
            var stats = ownerStats ?? PlayerProtoStats();
            if (stats == null) return;

            if (_addPerk == null)
            {
                var ms = AccessTools.GetDeclaredMethods(stats.GetType());
                _addPerk = ms.FirstOrDefault(x => x.Name == "AddPerk");
                _hasPerk = ms.FirstOrDefault(x => x.Name == "HasPerk");
                if (_addPerk == null) return;
                _perkEnumValue = Enum.ToObject(_addPerk.GetParameters()[0].ParameterType, FAKE_PERK_ID);
            }

            try
            {
                if (_hasPerk != null && (bool)_hasPerk.Invoke(stats, new object[] { _perkEnumValue }))
                {
                    if (Verbose.Value) SuitePlugin.Log.LogInfo("[兽语者] 该角色已有 268，跳过");
                    return;
                }
                _addPerk.Invoke(stats, new object[] { _perkEnumValue, long.MaxValue });
                if (Verbose.Value) SuitePlugin.Log.LogInfo("[兽语者] 已写入展示用特质 268");
            }
            catch (Exception e)
            {
                if (Verbose.Value) SuitePlugin.Log.LogWarning("[兽语者] AddPerk 失败：" + e.Message);
            }
        }

        private static long Now()
        {
            try
            {
                var gameType = AccessTools.TypeByName("Game");
                var world = AccessTools.Field(gameType, "World")?.GetValue(null);
                var wt = AccessTools.Field(gameType, "worldTime")?.GetValue(world);
                var timeProp = AccessTools.Property(wt?.GetType(), "Time");
                return timeProp != null ? Convert.ToInt64(timeProp.GetValue(wt, null)) : 0;
            }
            catch { return 0; }
        }
    }
}












