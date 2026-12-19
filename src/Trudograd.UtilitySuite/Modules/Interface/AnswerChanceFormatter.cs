using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
// Adapted from Trudograd.NuclearEdition (MIT License, Copyright (c) 2020 Albeoris)
using UnityEngine;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    public static class AnswerChanceFormatter
    {
        private struct CheckInfo
        {
            public Boolean IsProbability;
            public Boolean IsStat;
            public Single PlayerValue;
            public Int32 RequiredValue;
            public Single Probability;
            public String LabelKey;
        }

        // 亚洲语言（zh/cht/jp/ko）会清空 Localization.TagBeginBold/TagEndBold，
        // 因此粗体标签必须从 Localization 获取，不能写死。
        private static String ColorTagBegin => Localization.TagBeginBold + "<color=#ffffffff>[";
        private static String ColorTagEnd => "]</color>" + Localization.TagEndBold;

        public static void TryReplaceText(StateNode stateNode, ref String result)
        {
            DialogChanceRepresentation mode = DialogueCheckDisplayModule.DisplayChanceSuccess;
            Boolean formatActions = DialogueCheckDisplayModule.HighlightActionTags &&
                                    !String.IsNullOrWhiteSpace(DialogueCheckDisplayModule.ActionTagColors);
            List<CheckInfo> checks = mode == DialogChanceRepresentation.DoNotDisplay
                ? null
                : CollectChecks(stateNode);
            Boolean formatChecks = checks != null && checks.Count > 0;
            if (!formatChecks && !formatActions)
                return;

            String text = GameUtils.ToStyleText(result);
            Boolean checksChanged = false;
            if (formatChecks)
                text = FormatChecks(stateNode, text, mode, checks, out checksChanged);

            Boolean actionsChanged = false;
            if (formatActions)
                text = ApplyActionTagColors(text, out actionsChanged);

            if (checksChanged || actionsChanged)
                result = text;
        }

        private static String FormatChecks(StateNode stateNode, String text, DialogChanceRepresentation mode, List<CheckInfo> checks, out Boolean changed)
        {
            changed = false;
            Int32 firstBegin = text.IndexOf(ColorTagBegin, StringComparison.Ordinal);
            if (firstBegin < 0)
            {
                Debug.LogWarning($"[{"UtilitySuite"}] {nameof(EncounterAnswerNode_Prepare)}: Failed to process answer: {text}");
                return text;
            }

            var spans = new List<(Int32 Begin, Int32 End, String Inner)>();
            Int32 searchPos = 0;
            while (true)
            {
                Int32 colorIndexBegin = text.IndexOf(ColorTagBegin, searchPos, StringComparison.Ordinal);
                if (colorIndexBegin < 0)
                    break;

                Int32 colorIndexEnd = text.IndexOf(ColorTagEnd, colorIndexBegin + ColorTagBegin.Length, StringComparison.Ordinal);
                if (colorIndexEnd < 0)
                    break;

                Int32 innerStart = colorIndexBegin + ColorTagBegin.Length;
                spans.Add((colorIndexBegin, colorIndexEnd + ColorTagEnd.Length,
                    text.Substring(innerStart, colorIndexEnd - innerStart)));
                searchPos = colorIndexEnd + ColorTagEnd.Length;
            }

            if (spans.Count == 0)
            {
                Debug.LogWarning($"[{"UtilitySuite"}] {nameof(EncounterAnswerNode_Prepare)}: Failed to process answer: {text}");
                return text;
            }

            // 通过检定标签（技能/属性本地化名）匹配到对应的检定节点，
            // 而不是单纯按出现顺序配对；这样文本里多出的装饰性 / 无节点标签
            // 不会把后面的真正检定挤到错误的括号上。
            var labels = new String[checks.Count];
            Boolean anyLabel = false;
            for (Int32 i = 0; i < checks.Count; i++)
            {
                if (!String.IsNullOrEmpty(checks[i].LabelKey))
                {
                    try
                    {
                        String localized = Localization.Localize(checks[i].LabelKey);
                        if (!String.IsNullOrEmpty(localized) &&
                            !localized.Equals(checks[i].LabelKey, StringComparison.OrdinalIgnoreCase))
                        {
                            labels[i] = StripMarkup(localized);
                            if (!String.IsNullOrEmpty(labels[i]))
                                anyLabel = true;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            var used = new Boolean[checks.Count];
            var assigned = new Int32[spans.Count];
            for (Int32 i = 0; i < assigned.Length; i++)
                assigned[i] = -1;

            if (anyLabel)
            {
                for (Int32 i = 0; i < spans.Count; i++)
                {
                    String inner = StripMarkup(spans[i].Inner);
                    for (Int32 j = 0; j < checks.Count; j++)
                    {
                        if (used[j] || String.IsNullOrEmpty(labels[j]))
                            continue;
                        if (inner.IndexOf(labels[j], StringComparison.OrdinalIgnoreCase) >= 0 ||
                            labels[j].IndexOf(inner, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            assigned[i] = j;
                            used[j] = true;
                            break;
                        }
                    }
                }
            }

            Int32 unmatchedSpans = 0;
            Int32 unusedChecks = 0;
            for (Int32 i = 0; i < assigned.Length; i++)
                if (assigned[i] < 0) unmatchedSpans++;
            for (Int32 j = 0; j < used.Length; j++)
                if (!used[j]) unusedChecks++;

            // 标签全部不可用（或实在匹配不上且两边的数量刚好一致）时，
            // 退回按顺序配对，保持旧行为。
            if (unmatchedSpans > 0 && unusedChecks > 0 && (!anyLabel || unmatchedSpans == unusedChecks))
            {
                Int32 cursor = 0;
                for (Int32 i = 0; i < assigned.Length; i++)
                {
                    if (assigned[i] >= 0)
                        continue;
                    while (cursor < checks.Count && used[cursor])
                        cursor++;
                    if (cursor >= checks.Count)
                        break;
                    assigned[i] = cursor;
                    used[cursor] = true;
                }
            }

            var sb = new StringBuilder();
            Int32 pos = 0;
            Int32 replaced = 0;
            for (Int32 i = 0; i < spans.Count; i++)
            {
                var span = spans[i];
                Int32 checkIndex = assigned[i];
                if (checkIndex < 0)
                {
                    sb.Append(text, pos, span.End - pos);
                    pos = span.End;
                    continue;
                }

                sb.Append(text, pos, span.Begin - pos);

                CheckInfo check = checks[checkIndex];
                String ownerId = $"{stateNode.GetType().FullName}: {stateNode.gameObject.GetInstanceID()}";
                if (checkIndex > 0)
                    ownerId += "#" + checkIndex;

                Color color;
                String suffix = ColorTagEnd;
                if (check.IsProbability)
                {
                    // 概率检定直接按 50/80 阈值分段染色。
                    color = GetProbabilityThresholdColor(check.Probability);
                }
                else if (mode == DialogChanceRepresentation.Value)
                    FormatValue(check.PlayerValue, check.RequiredValue, out color, out suffix);
                else if (mode == DialogChanceRepresentation.Segments)
                    FormatSegments(check.PlayerValue, check.RequiredValue, check.IsStat, out color);
                else
                    FormatChance(ownerId, check.PlayerValue, check.RequiredValue, check.IsStat, mode, out color, ref suffix);

                Byte r = (Byte) (color.r * 255);
                Byte g = (Byte) (color.g * 255);
                Byte b = (Byte) (color.b * 255);
                Byte a = (Byte) (color.a * 255);
                sb.Append(Localization.TagBeginBold);
                sb.Append($"<color=#{r:x2}{g:x2}{b:x2}{a:x2}>[");
                // 保留括号中的技能/属性名称。
                sb.Append(span.Inner);
                sb.Append(suffix);

                pos = span.End;
                replaced++;
            }

            if (replaced == 0)
            {
                Debug.LogWarning($"[{"UtilitySuite"}] {nameof(EncounterAnswerNode_Prepare)}: Failed to process answer: {text}");
                return text;
            }

            sb.Append(text, pos, text.Length - pos);
            changed = true;
            return sb.ToString();
        }

        private static String StripMarkup(String value)
        {
            if (String.IsNullOrEmpty(value))
                return "";
            var sb = new StringBuilder(value.Length);
            Boolean inTag = false;
            foreach (Char c in value)
            {
                if (c == '<')
                {
                    inTag = true;
                    continue;
                }
                if (c == '>')
                {
                    inTag = false;
                    continue;
                }
                if (!inTag)
                    sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        private static String ApplyActionTagColors(String text, out Boolean changed)
        {
            changed = false;
            if (String.IsNullOrEmpty(text))
                return text;

            List<KeyValuePair<String, Color>> rules = ParseActionTagRules(DialogueCheckDisplayModule.ActionTagColors);
            if (rules.Count == 0)
                return text;

            var sb = new StringBuilder(text.Length + 32);
            Int32 pos = 0;
            while (pos < text.Length)
            {
                Int32 open = text.IndexOf('[', pos);
                if (open < 0)
                {
                    sb.Append(text, pos, text.Length - pos);
                    break;
                }

                Int32 close = text.IndexOf(']', open + 1);
                if (close < 0)
                {
                    sb.Append(text, pos, text.Length - pos);
                    break;
                }

                sb.Append(text, pos, open - pos);
                String inner = text.Substring(open + 1, close - open - 1);
                Color color = default;
                Boolean matched = false;
                Boolean insideColorTag = false;
                if (open > 0)
                {
                    Int32 lt = text.LastIndexOf('<', open - 1);
                    if (lt >= 0)
                    {
                        Int32 gt = text.IndexOf('>', lt);
                        if (gt == open - 1 &&
                            text.Substring(lt, Math.Min(6, text.Length - lt)).Equals("<color", StringComparison.OrdinalIgnoreCase))
                            insideColorTag = true;
                    }
                }
                if (!insideColorTag && inner.IndexOf('<') < 0 && inner.IndexOf('>') < 0)
                {
                    foreach (var rule in rules)
                    {
                        if (!String.IsNullOrEmpty(rule.Key) &&
                            inner.IndexOf(rule.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            color = rule.Value;
                            matched = true;
                            break;
                        }
                    }
                }

                if (matched)
                {
                    sb.Append("<color=#").Append(ToHexRgb(color)).Append(">[");
                    sb.Append(inner);
                    sb.Append("]</color>");
                    changed = true;
                }
                else
                {
                    sb.Append('[').Append(inner).Append(']');
                }

                pos = close + 1;
            }

            return changed ? sb.ToString() : text;
        }

        private static List<KeyValuePair<String, Color>> ParseActionTagRules(String config)
        {
            var rules = new List<KeyValuePair<String, Color>>();
            if (String.IsNullOrWhiteSpace(config))
                return rules;

            foreach (String entry in config.Split(';'))
            {
                if (String.IsNullOrWhiteSpace(entry))
                    continue;
                Int32 eq = entry.IndexOf('=');
                if (eq <= 0)
                    continue;

                String keyword = entry.Substring(0, eq).Trim();
                String colorText = entry.Substring(eq + 1).Trim();
                if (keyword.Length == 0 || colorText.Length == 0)
                    continue;
                if (!colorText.StartsWith("#"))
                    colorText = "#" + colorText;
                if (ColorUtility.TryParseHtmlString(colorText, out Color color))
                    rules.Add(new KeyValuePair<String, Color>(keyword, color));
            }

            return rules;
        }

        private static String ToHexRgb(Color color)
        {
            Byte r = (Byte)(Mathf.Clamp01(color.r) * 255);
            Byte g = (Byte)(Mathf.Clamp01(color.g) * 255);
            Byte b = (Byte)(Mathf.Clamp01(color.b) * 255);
            return $"{r:x2}{g:x2}{b:x2}";
        }

        private static List<CheckInfo> CollectChecks(StateNode stateNode)
        {
            var checks = new List<CheckInfo>();
            var seen = new HashSet<StateNode>();

            List<StateNode> ancestors = GetAncestorConditions(stateNode);
            foreach (StateNode node in ancestors)
                AddSkillOrStatCheck(node, checks, seen);

            foreach (StateNode node in GetConditionSubtree(stateNode))
                AddSkillOrStatCheck(node, checks, seen);

            if (checks.Count > 0)
                return checks;

            foreach (StateNode node in ancestors)
                AddProbabilityCheck(node, stateNode, checks, seen);

            foreach (StateNode node in GetConditionSubtree(stateNode))
                AddProbabilityCheck(node, stateNode, checks, seen);

            return checks;
        }

        private static void AddSkillOrStatCheck(StateNode node, List<CheckInfo> checks, HashSet<StateNode> seen)
        {
            if (node is HasSkillNode skillNode)
            {
                if (!seen.Add(node))
                    return;
                checks.Add(new CheckInfo
                {
                    IsStat = false,
                    PlayerValue = Game.World.Player.CharacterComponent.Character.Stats.GetSkill(skillNode.skill),
                    RequiredValue = skillNode.value,
                    LabelKey = "skills." + skillNode.skill.ToString().ToLower()
                });
            }
            else if (node is HasStatNode statNode)
            {
                if (!seen.Add(node))
                    return;
                checks.Add(new CheckInfo
                {
                    IsStat = true,
                    PlayerValue = Game.World.Player.CharacterComponent.Character.Stats.GetPrimaryValue(statNode.stat, true),
                    RequiredValue = statNode.value,
                    LabelKey = "stats." + statNode.stat.ToString().ToLower()
                });
            }
            else if (node is HasKeywordNode keywordNode)
            {
                if (!String.IsNullOrEmpty(keywordNode.key))
                {
                    StateNode source = ConditionContext.ResolveKeyword(keywordNode.key);
                    if (source != null)
                        AddSkillOrStatCheck(source, checks, seen);
                }
            }
        }

        private static void AddProbabilityCheck(StateNode node, StateNode stateNode, List<CheckInfo> checks, HashSet<StateNode> seen)
        {
            if (node is DiceByValueNode diceNode && TryReadDiceChance(diceNode, stateNode, out Single diceProbability))
            {
                if (!seen.Add(node))
                    return;
                checks.Add(new CheckInfo
                {
                    IsProbability = true,
                    Probability = diceProbability
                });
            }
            else if (node is EncounterInitChanceNode chanceNode && TryReadInitChance(chanceNode, stateNode, out Single initProbability))
            {
                if (!seen.Add(node))
                    return;
                checks.Add(new CheckInfo
                {
                    IsProbability = true,
                    Probability = initProbability
                });
            }
        }

        private static List<StateNode> GetAncestorConditions(StateNode stateNode)
        {
            var chain = new List<StateNode>();
            Boolean started = false;
            foreach (StateNode node in ConditionContext.ActiveNodes)
            {
                if (!started)
                {
                    if (ReferenceEquals(node, stateNode))
                        started = true;
                    continue;
                }

                if (node is HasSkillNode ||
                    node is HasStatNode ||
                    node is HasKeywordNode ||
                    node is DiceByValueNode ||
                    node is EncounterInitChanceNode)
                {
                    chain.Add(node);
                    continue;
                }

                // 中间可能夹着 FractionIsEnemyRelationshipNode、表现/线性动作
                // 等任意包装节点，全部穿过；只在进入上一条对话/分支节点时停止，
                // 避免把外层全局条件套到当前选项上。
                if (IsDialogueBoundary(node))
                    break;
            }

            chain.Reverse();
            return chain;
        }

        private static Boolean TryReadDiceChance(DiceByValueNode diceNode, StateNode stateNode, out Single probability)
        {
            probability = 0;
            Entity entity = GetEntity(diceNode) ?? GetEntity(stateNode);
            if (entity == null)
                return false;
            if (String.IsNullOrEmpty(diceNode.key) || diceNode.max <= 0)
                return false;
            if (!Int32.TryParse(entity.GetValueOrZero(diceNode.key), out Int32 value))
                return false;

            probability = Mathf.Clamp01((Single) value / diceNode.max);
            return true;
        }

        private static Boolean TryReadInitChance(EncounterInitChanceNode chanceNode, StateNode stateNode, out Single probability)
        {
            probability = 0;
            Entity entity = GetEntity(chanceNode) ?? GetEntity(stateNode);
            if (entity == null)
                return false;
            if (String.IsNullOrEmpty(chanceNode.key))
                return false;
            if (!Int32.TryParse(entity.GetValueOrZero(chanceNode.key), out Int32 percent))
                return false;

            probability = Mathf.Clamp01(percent / 100.0f);
            return true;
        }

        private static Entity GetEntity(StateNode node)
        {
            // 部分条件节点没有 gameObject，直接取组件会空引用。
            if (node == null || node.gameObject == null)
                return null;

            EntityComponent component = node.gameObject.GetComponent<EntityComponent>();
            return component != null ? component.Entity : null;
        }

        private static IEnumerable<StateNode> GetConditionSubtree(StateNode stateNode)
        {
            var visited = new HashSet<StateNode>();
            if (stateNode.SubStates == null)
                yield break;

            foreach (StateNode child in stateNode.SubStates)
            {
                foreach (StateNode node in WalkConditions(child, visited))
                    yield return node;
            }
        }

        private static IEnumerable<StateNode> WalkConditions(StateNode node, HashSet<StateNode> visited)
        {
            if (node == null || !visited.Add(node))
                yield break;

            // 性别分支：HasStatNode 位于 IsFemaleNode 的两条分支里，
            // 男性走 Done(1)，女性走 Done(0)，只取玩家实际走的那一支。
            if (node is IsFemaleNode)
            {
                StateNode chosen = null;
                if (node.SubStates != null && node.SubStates.Length > 0)
                {
                    Int32 index = GetPlayerIsMale() ? 1 : 0;
                    if (index >= node.SubStates.Length)
                        index = 0;
                    chosen = node.SubStates[index];
                }
                if (chosen != null)
                {
                    foreach (StateNode descendant in WalkConditions(chosen, visited))
                        yield return descendant;
                }
                yield break;
            }

            if (IsDialogueBoundary(node))
                yield break;

            yield return node;

            if (node.SubStates == null)
                yield break;

            foreach (StateNode child in node.SubStates)
            {
                foreach (StateNode descendant in WalkConditions(child, visited))
                    yield return descendant;
            }
        }

        private static Boolean GetPlayerIsMale()
        {
            try
            {
                Character character = Game.World.Player.CharacterComponent.Character;
                return character.creatureProto.IsMale();
            }
            catch
            {
                return true;
            }
        }

        private static Boolean IsConditionLike(StateNode node)
        {
            // 只遍历条件类/线性动作类节点，避免进入对话分支，
            // 否则会把后续选项的检定错误套到当前选项上。
            if (node is DummyNode)
                return true;
            if (node is IsFemaleNode)
                return true;

            String name = node.GetType().Name;
            if (IsPresentationWrapper(name) || IsLinearActionWrapper(name))
                return true;

            return name.StartsWith("Has") ||
                   name.StartsWith("NotebookHas") ||
                   name.StartsWith("QuestStatus") ||
                   name.StartsWith("PlayerHas") ||
                   name.StartsWith("PlayerPerk") ||
                   name.StartsWith("PlayerStat") ||
                   name.StartsWith("PlayerGameDifficult") ||
                   name.StartsWith("CharacterHas") ||
                   name.StartsWith("CharacterIs") ||
                   name.StartsWith("InventoryHas") ||
                   name.StartsWith("Compare") ||
                   name.StartsWith("Encounter") ||
                   name.StartsWith("Math") ||
                   name.StartsWith("Random") ||
                   name.StartsWith("Dice") ||
                   name.StartsWith("ObjectCheck");
        }

        private static Boolean IsDialogueBoundary(StateNode node)
        {
            if (node == null)
                return true;
            String name = node.GetType().Name;
            return name.EndsWith("PhraseNode") ||
                   name.EndsWith("AnswerNode") ||
                   name.EndsWith("EndNode") ||
                   name.EndsWith("ContinueNode");
        }

        private static Boolean IsPresentationWrapper(String name)
        {
            // 部分选项会先经过头像/名字等表现节点，再进入实际检定节点。
            return name == "DialogPortraitNode" ||
                   name == "DialogRichPortraitNode" ||
                   name == "DialogShowNameNode" ||
                   name == "DialogShowCustomNameNode" ||
                   name == "DialogShowAliasNameNode" ||
                   name == "DialogBackgroundNode" ||
                   name == "DialogAvatarNode" ||
                   name == "DialogUpdateHealthBarNode" ||
                   name == "DialogSetRandomAnswersOrderNode" ||
                   name == "SetupCameraNode" ||
                   name == "StoryPictureNode" ||
                   name == "StoryFadeEffectNode" ||
                   name == "StoryStopVoiceNode";
        }

        private static Boolean IsLinearActionWrapper(String name)
        {
            // 选项检定前可能插入设置关键字/经验等单链动作节点。
            return name.StartsWith("Add") ||
                   name.StartsWith("Remove") ||
                   name.StartsWith("Set");
        }

        private static void FormatValue(Single playerValue, Int32 requiredValue, out Color color, out String suffix)
        {
            color = playerValue >= requiredValue
                ? Color.green
                : Color.red;

            suffix = $" {playerValue} / {requiredValue}{ColorTagEnd}";
        }

        private static Int32 GetInaccuracy(Int32 requiredValue, Boolean isStat)
        {
            if (isStat)
                return DialogueCheckDisplayModule.DisplayChanceStatInaccuracy;

            return DialogueCheckDisplayModule.DisplayChanceAbsoluteInaccuracy + DialogueCheckDisplayModule.DisplayChanceRelativeInaccuracy * requiredValue / 100;
        }

        private static void FormatSegments(Single playerValue, Int32 requiredValue, Boolean isStat, out Color color)
        {
            Int32 inaccuracy = GetInaccuracy(requiredValue, isStat);
            Int32 minValue = requiredValue - inaccuracy;
            Int32 maxValue = requiredValue + inaccuracy;

            if (playerValue < minValue)
                color = Color.red;
            else if (playerValue > maxValue)
                color = Color.green;
            else
                color = Color.yellow;
        }

        private static Color GetProbabilityGradientColor(Single probability)
        {
            probability = Mathf.Clamp01(probability);
            return probability < 0.5f
                ? new Color(1.0f, probability / 0.5f, 0.0f)
                : new Color(1.0f - (probability - 0.5f) / 0.75f, 1.0f, 0.0f);
        }

        private static Color GetProbabilityThresholdColor(Single probability)
        {
            Int32 percent = Mathf.RoundToInt(Mathf.Clamp01(probability) * 100.0f);
            Int32 low = Mathf.Clamp(DialogueCheckDisplayModule.ProbabilityLowThreshold, 0, 100);
            Int32 high = Mathf.Clamp(DialogueCheckDisplayModule.ProbabilityHighThreshold, 0, 100);
            if (low > high)
            {
                low = 50;
                high = 80;
            }

            if (percent >= high)
                return Color.green;
            if (percent >= low)
                return Color.yellow;
            return Color.red;
        }

        private static void FormatChance(String ownerId, Single playerValue, Int32 requiredValue, Boolean isStat, DialogChanceRepresentation displayChanceMode, out Color color, ref String suffix)
        {
            Int32 inaccuracy = GetInaccuracy(requiredValue, isStat);

            // 按节点 ownerId 固定抖动，避免同一选项每次刷新数值都变化。
            requiredValue += PersistentRandom.Get(ownerId, -inaccuracy / 2, inaccuracy / 2 + 1);

            Single probability;
            if (inaccuracy <= 0)
            {
                probability = playerValue >= requiredValue ? 1.0f : 0.0f;
            }
            else
            {
                Int32 minValue = requiredValue - inaccuracy;
                Int32 maxValue = requiredValue + inaccuracy;
                probability = Mathf.Clamp((playerValue - minValue) / (maxValue - minValue), 0, 1);
            }

            color = GetProbabilityGradientColor(probability);

            if (displayChanceMode == DialogChanceRepresentation.Percent)
            {
                Int32 percent = (Int32) (probability * 100);
                suffix = $" {percent}%{ColorTagEnd}";
            }
        }
    }
}
