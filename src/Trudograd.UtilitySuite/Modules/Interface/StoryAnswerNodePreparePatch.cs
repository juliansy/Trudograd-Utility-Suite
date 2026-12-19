using System;
using HarmonyLib;
using UnityEngine;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    /// <summary>
    /// 卡片式/故事对话的选项文本染色。
    /// </summary>
    [HarmonyPatch(typeof(StoryAnswerNode), "Prepare")]
    internal sealed class StoryAnswerNode_Prepare
    {
        static StoryAnswerNode_Prepare()
        {
            Debug.Log($"[{"UtilitySuite"}] Apply patch: {nameof(StoryAnswerNode_Prepare)}");
        }

        public static void Postfix(StoryAnswerNode __instance, ref String __result)
        {
            try
            {
                AnswerChanceFormatter.TryReplaceText(__instance, ref __result);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[{"UtilitySuite"}] {nameof(StoryAnswerNode_Prepare)}: Failed to process answer: {__result}. Error: {ex}");
            }
        }
    }
}
