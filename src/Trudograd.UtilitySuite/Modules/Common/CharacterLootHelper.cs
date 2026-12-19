using System;

namespace Trudograd.UtilitySuite.Modules.Common
{
    internal static class CharacterLootHelper
    {
        public static bool TryGetLootCost(CharacterComponent characterComponent, out int itemsCost)
        {
            if (!characterComponent.IsDead())
            {
                itemsCost = default;
                return false;
            }

            const string key = "Trudograd.UtilitySuite.PlayerSelection_ShowOutline.OnDeadLoot";
            if (!characterComponent.Character.HasKey(key))
            {
                characterComponent.Character.AddKey(key);
                bool fromCannibal = Game.World.Player.CharacterComponent.Character.CharProto.Stats.HasPerk(CharacterStats.Perk.Cannibal);
                characterComponent.OnDeadLoot(fromCannibal);
            }

            itemsCost = characterComponent.Character.GetItemsCost();
            return true;
        }
    }
}
