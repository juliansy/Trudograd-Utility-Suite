using ABBG;
using BepInEx.Configuration;
using HarmonyLib;
using Trudograd.UtilitySuite.Modules.Common;

namespace Trudograd.UtilitySuite.Modules.Minigames
{
    public sealed class BombaganTweaksModule : SuiteModule
    {
        public override string Section => "Minigames.BombaganTweaks";
        public override string DisplayName => "爆弹牌操作增强";

        internal static ConfigEntry<bool> ClickOnceToPlayCard;
        internal static ConfigEntry<bool> RightClickToDiscardCard;
        internal static ConfigEntry<bool> PlayerRoundEndAuto;
        internal static ConfigEntry<bool> OpponentRoundEndAuto;

        public override void BindOptions(ConfigFile config)
        {
            ClickOnceToPlayCard = config.Bind(Section, "ClickOnceToPlayCard", true,
                "单击出一张牌（原版为双击）；关闭则恢复双击/拖拽。");
            RightClickToDiscardCard = config.Bind(Section, "RightClickToDiscardCard", true,
                "右键点击卡牌弃牌（替代查看卡牌描述）。");
            PlayerRoundEndAuto = config.Bind(Section, "PlayerRoundEndAuto", true,
                "玩家没有可用卡牌时自动结束回合。");
            OpponentRoundEndAuto = config.Bind(Section, "OpponentRoundEndAuto", true,
                "对手回合自动结束。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            h.CreateClassProcessor(typeof(ABBGHUD_OnMouseDown)).Patch();
            h.CreateClassProcessor(typeof(PlayCardAction_OnEndAction)).Patch();
            h.CreateClassProcessor(typeof(ProcessOpponentInputAction_OnEndAction)).Patch();
            SuitePlugin.Log.LogInfo("[Minigames.BombaganTweaks] loaded (clickOnce=" + ClickOnceToPlayCard.Value
                + ", rightDiscard=" + RightClickToDiscardCard.Value + ")");
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
        }
    }

    [HarmonyPatch(typeof(ABBGHUD), nameof(ABBGHUD.OnMouseDown))]
    internal sealed class ABBGHUD_OnMouseDown
    {
        public static bool Prefix(ABBGHUD __instance, DragObject dragObject, bool leftButton)
        {
            return leftButton ? ProcessLeft(__instance, dragObject) : ProcessRight(__instance, dragObject);
        }

        private static bool ProcessLeft(ABBGHUD __instance, DragObject dragObject)
        {
            if (!BombaganTweaksModule.ClickOnceToPlayCard.Value) return true;
            if (__instance.Main.Board.Mode == ABBG.ABBG.Mode.Tutorial) return true;
            if (__instance.Main.Board.SelectedCards.IsMultiselectMode()) return true;
            if (dragObject is CardHUD)
            {
                __instance.OnDoubleClick(dragObject);
                return false;
            }
            return true;
        }

        private static bool ProcessRight(ABBGHUD __instance, DragObject dragObject)
        {
            if (!BombaganTweaksModule.RightClickToDiscardCard.Value) return true;
            var main = __instance.Main;
            if (main.Board.Mode == ABBG.ABBG.Mode.Tutorial) return true;
            Selection selectedCards = main.Board.SelectedCards;
            if (selectedCards.IsMultiselectMode()) return true;
            if (main.Board.GetAblilityToDrawCards() != Board.PlayerType.Hero) return true;
            if (dragObject is CardHUD card)
            {
                main.AddCommand(new DrawCardsModeCommand(Board.LocationType.PlayerHand));
                main.Board.SelectedCards.Toggle(card.Item);
                main.AddCommand(new DrawCardsCommand());
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayCardAction), "OnEndAction")]
    internal sealed class PlayCardAction_OnEndAction
    {
        public static void Postfix(PlayCardAction __instance)
        {
            if (!BombaganTweaksModule.PlayerRoundEndAuto.Value) return;
            if (__instance.Board.Mode == ABBG.ABBG.Mode.Tutorial) return;
            if (__instance.Board.Side != Board.PlayerType.Hero) return;
            Validator validator = __instance.Board.Validator;
            foreach (Card card in __instance.Board.GetCards(Board.LocationType.PlayerHand))
            {
                validator.SetCard(card);
                if (validator.CanPlayCard() == 0)
                {
                    validator.Reset();
                    return;
                }
            }
            validator.Reset();
            __instance.Board.Main.AddCommand(new NextTurnCommand());
        }
    }

    [HarmonyPatch(typeof(ProcessOpponentInputAction), "OnEndAction")]
    internal sealed class ProcessOpponentInputAction_OnEndAction
    {
        public static void Postfix(ProcessOpponentInputAction __instance)
        {
            if (!BombaganTweaksModule.OpponentRoundEndAuto.Value) return;
            if (__instance.Board.Mode == ABBG.ABBG.Mode.Tutorial) return;
            __instance.Board.Main.AddCommand(new NextTurnCommand());
        }
    }
}
