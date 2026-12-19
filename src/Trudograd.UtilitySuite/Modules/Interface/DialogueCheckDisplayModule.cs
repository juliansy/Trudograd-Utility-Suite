using BepInEx.Configuration;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    public enum DialogChanceRepresentation
    {
        DoNotDisplay = 0,
        Segments = 1,
        Gradient = 2,
        Percent = 3,
        Value = 4
    }

    /// <summary>Dialog check value/coloring and action tag coloring, adapted from Trudograd.NuclearEdition (MIT, Albeoris).</summary>
    public sealed class DialogueCheckDisplayModule : SuiteModule
    {
        public override string Section => "Interface.DialogueCheckDisplay";
        public override string DisplayName => "对话检定与选项提示";

        internal static ConfigEntry<int> DisplayMode;
        internal static ConfigEntry<int> AbsoluteInaccuracy;
        internal static ConfigEntry<int> RelativeInaccuracy;
        internal static ConfigEntry<int> StatInaccuracy;
        internal static ConfigEntry<int> LowThreshold;
        internal static ConfigEntry<int> HighThreshold;
        internal static ConfigEntry<bool> EnableActionTags;
        internal static ConfigEntry<string> ActionTagColorRules;
        internal static ConfigEntry<bool> VerboseLogging;

        internal static DialogChanceRepresentation DisplayChanceSuccess =>
            (DialogChanceRepresentation)System.Math.Max(0, System.Math.Min(4, DisplayMode.Value));
        internal static int DisplayChanceAbsoluteInaccuracy => AbsoluteInaccuracy.Value;
        internal static int DisplayChanceRelativeInaccuracy => RelativeInaccuracy.Value;
        internal static int DisplayChanceStatInaccuracy => StatInaccuracy.Value;
        internal static int ProbabilityLowThreshold => LowThreshold.Value;
        internal static int ProbabilityHighThreshold => HighThreshold.Value;
        internal static bool HighlightActionTags => EnableActionTags.Value;
        internal static string ActionTagColors => ActionTagColorRules.Value;

        public override void BindOptions(ConfigFile config)
        {
            DisplayMode = config.Bind(Section, "DisplayMode", 4,
                new ConfigDescription("检定显示模式：0 不显示，1 色段，2 渐变，3 百分比，4 精确当前值/需求值。", new AcceptableValueRange<int>(0, 4)));
            AbsoluteInaccuracy = config.Bind(Section, "SkillAbsoluteInaccuracy", 20,
                new ConfigDescription("技能检定的绝对误差。", new AcceptableValueRange<int>(0, 100)));
            RelativeInaccuracy = config.Bind(Section, "SkillRelativeInaccuracyPercent", 0,
                new ConfigDescription("技能检定的相对误差百分比。", new AcceptableValueRange<int>(0, 100)));
            StatInaccuracy = config.Bind(Section, "StatAbsoluteInaccuracy", 1,
                new ConfigDescription("主属性检定的绝对误差（属性上限约 11，建议 0 或 1）。", new AcceptableValueRange<int>(0, 10)));
            LowThreshold = config.Bind(Section, "ProbabilityLowThresholdPercent", 50,
                new ConfigDescription("概率检定低于该百分比显示红色。", new AcceptableValueRange<int>(0, 100)));
            HighThreshold = config.Bind(Section, "ProbabilityHighThresholdPercent", 80,
                new ConfigDescription("概率检定达到或高于该百分比显示绿色。", new AcceptableValueRange<int>(0, 100)));
            EnableActionTags = config.Bind(Section, "EnableActionTagColors", true,
                "为对话中的行动/意图标签着色（如 [攻击]、[说谎]、[等待]）。");
            ActionTagColorRules = config.Bind(Section, "ActionTagColorRules",
                "攻击=#C86428;战斗=#C86428;自卫=#C86428;先发制人=#C86428;主动出击=#C86428;开火=#C86428;射击=#C86428;威胁=#C86428;还击=#C86428;反抗=#C86428;击杀=#C86428;杀掉=#C86428;杀了=#C86428;干掉=#C86428;亮出武器=#C86428;举起武器=#C86428;准备战斗=#C86428;说谎=#C792EA;欺骗=#C792EA;隐瞒=#C792EA;假装=#C792EA;伪装=#C792EA;骗=#C792EA;离开=#5B9BD5;走开=#5B9BD5;退出=#5B9BD5;告辞=#5B9BD5;告别=#5B9BD5;道别=#5B9BD5;返回之前的菜单=#5B9BD5;返回菜单=#5B9BD5;离去=#5B9BD5;回见=#5B9BD5;再见=#5B9BD5;远离=#5B9BD5;不再打扰=#5B9BD5;不再理会=#5B9BD5;走回=#5B9BD5;结束对话=#5B9BD5;等待=#D9A441;等候=#D9A441;观望=#D9A441;沉默=#D9A441;缄口=#D9A441;不语=#D9A441;倾听=#D9A441;听完=#D9A441;打量=#D9A441;注视=#D9A441;盯着=#D9A441;瞥=#D9A441;扫视=#D9A441;观察=#D9A441;环顾=#D9A441;凝视=#D9A441;望向=#D9A441;看着=#D9A441;看看=#D9A441;静等=#D9A441;耸肩=#9AA7B2;点头=#9AA7B2;摇头=#9AA7B2;叹气=#9AA7B2;挥手=#9AA7B2;举手=#9AA7B2;鼓掌=#9AA7B2;拍了拍手=#9AA7B2;拍拍手=#9AA7B2;清嗓子=#9AA7B2;咳嗽=#9AA7B2;眨眼=#9AA7B2;打哈欠=#9AA7B2;皱眉=#9AA7B2;微笑=#9AA7B2;冷笑=#9AA7B2;苦笑=#9AA7B2;伸懒腰=#9AA7B2;握手=#9AA7B2;握了握手=#9AA7B2;指了指=#9AA7B2;指着=#9AA7B2;伸手=#9AA7B2;抱着双臂=#9AA7B2;交叉双臂=#9AA7B2;转身=#9AA7B2;举起双手=#9AA7B2",
                "行动标签染色规则：按优先级排列，关键词=#RRGGBB，多个用分号分隔；命中第一条规则即停止。");
            VerboseLogging = config.Bind(Section, "VerboseLogging", false, "输出模块调试日志。");
        }

        public override void OnEnable()
        {
            var h = new HarmonyLib.Harmony(HarmonyId);
            h.CreateClassProcessor(typeof(DialogAnswerNode_Prepare)).Patch();
            h.CreateClassProcessor(typeof(EncounterAnswerNode_Prepare)).Patch();
            h.CreateClassProcessor(typeof(StoryAnswerNode_Prepare)).Patch();
            h.CreateClassProcessor(typeof(Game_PlayState_Context)).Patch();
            h.CreateClassProcessor(typeof(AddKeywordNode_Context)).Patch();
            h.CreateClassProcessor(typeof(CharacterComponent_DialogContext)).Patch();
            SuitePlugin.Log.LogInfo("[Interface.DialogueCheckDisplay] loaded (mode=" + DisplayMode.Value
                + ", stat inaccuracy=" + StatInaccuracy.Value + ", action tags=" + EnableActionTags.Value + ")");
        }

        public override void OnDisable()
        {
            HarmonyLib.Harmony.UnpatchID(HarmonyId);
        }
    }
}
