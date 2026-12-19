using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
// Adapted from Trudograd.NuclearEdition (MIT License, Copyright (c) 2020 Albeoris)

namespace Trudograd.UtilitySuite.Modules.Interface
{
    /// <summary>
    /// Tracks the StateNode call stack while Game.PlayState prepares/starts
    /// nodes. Some dialog answers are children of a condition node
    /// (HasSkillNode/HasStatNode) instead of owning the condition as a
    /// descendant, and the child is started later from the parent's Process(),
    /// so the parent must be tracked around the whole PlayState call.
    /// </summary>
    internal static class ConditionContext
    {
        private static readonly List<StateNode> Stack = new List<StateNode>();
        private static readonly Dictionary<String, StateNode> KeywordChecks =
            new Dictionary<String, StateNode>(StringComparer.OrdinalIgnoreCase);

        public static void RememberKeyword(String key, StateNode conditionNode)
        {
            if (String.IsNullOrEmpty(key) || conditionNode == null)
                return;
            KeywordChecks[key] = conditionNode;
        }

        public static StateNode ResolveKeyword(String key)
        {
            if (String.IsNullOrEmpty(key))
                return null;
            KeywordChecks.TryGetValue(key, out StateNode node);
            return node;
        }

        public static void LoadKeywordMapFromDialog(TextAsset asset)
        {
            if (asset == null || String.IsNullOrEmpty(asset.text))
                return;

            StateNode root = StateNode.LoadSequenceFromString(asset.text);
            if (root == null)
                return;

            var map = new Dictionary<String, StateNode>(StringComparer.OrdinalIgnoreCase);
            ScanDialogGraph(root, null, new HashSet<StateNode>(), map);
            KeywordChecks.Clear();
            foreach (var pair in map)
                KeywordChecks[pair.Key] = pair.Value;
        }

        private static void ScanDialogGraph(StateNode node, StateNode check, HashSet<StateNode> visited, Dictionary<String, StateNode> map)
        {
            if (node == null || !visited.Add(node))
                return;

            if (node is HasStatNode || node is HasSkillNode)
                check = node;
            else if (node is AddKeywordNode add && !String.IsNullOrEmpty(add.key) && check != null)
                map[add.key] = check;
            else if (node is DialogPhraseNode || node is DialogAnswerNode || node is DialogEndNode)
                check = null;

            if (node.SubStates == null)
                return;
            foreach (StateNode child in node.SubStates)
                ScanDialogGraph(child, check, visited, map);
        }

        public static void Push(StateNode node)
        {
            if (node != null)
                Stack.Add(node);
        }

        public static void Pop(StateNode node)
        {
            if (node == null)
                return;

            for (Int32 i = Stack.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(Stack[i], node))
                {
                    Stack.RemoveAt(i);
                    return;
                }
            }
        }

        public static IEnumerable<StateNode> ActiveNodes
        {
            get
            {
                for (Int32 i = Stack.Count - 1; i >= 0; i--)
                    yield return Stack[i];
            }
        }
    }

    [HarmonyPatch(typeof(Game), "PlayState", new[] { typeof(StateNode), typeof(GameObject), typeof(Boolean) })]
    internal static class Game_PlayState_Context
    {
        private static void Prefix(StateNode __0) => ConditionContext.Push(__0);
        private static void Postfix(StateNode __0) => ConditionContext.Pop(__0);
    }

    // 部分选项用 HasKeywordNode 表示检定结果，而真正设置该关键字的
    // AddKeywordNode 位于此前的 HasStatNode / HasSkillNode 分支里。
    // 记录关键字被设置时最近的检定节点，供选项染色查询。
    [HarmonyPatch(typeof(AddKeywordNode), "Start")]
    internal static class AddKeywordNode_Context
    {
        private static void Prefix(AddKeywordNode __instance)
        {
            try
            {
                if (__instance == null || String.IsNullOrEmpty(__instance.key))
                    return;

                foreach (StateNode node in ConditionContext.ActiveNodes)
                {
                    if (ReferenceEquals(node, __instance))
                        continue;
                    if (node is HasStatNode || node is HasSkillNode)
                    {
                        ConditionContext.RememberKeyword(__instance.key, node);
                        return;
                    }
                    if (node is DialogPhraseNode || node is DialogAnswerNode)
                        return;
                }
            }
            catch
            {
            }
        }
    }

    [HarmonyPatch(typeof(CharacterComponent), "PlayState", new[] { typeof(TextAsset), typeof(GameObject) })]
    internal static class CharacterComponent_DialogContext
    {
        private static void Prefix(TextAsset __0)
        {
            try
            {
                ConditionContext.LoadKeywordMapFromDialog(__0);
            }
            catch
            {
            }
        }
    }
}
