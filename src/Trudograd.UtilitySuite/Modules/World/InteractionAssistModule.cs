using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Trudograd.UtilitySuite.Modules.Common;
using Object = UnityEngine.Object;

namespace Trudograd.UtilitySuite.Modules.World
{
    public sealed class InteractionAssistModule : SuiteModule
    {
        public override string Section => "World.InteractionAssist";
        public override string DisplayName => "高亮交互辅助";

        internal static ConfigEntry<bool> AutoOpenLocked;
        internal static ConfigEntry<bool> AutoUseVendingCoin;

        public override void BindOptions(ConfigFile config)
        {
            AutoOpenLocked = config.Bind(Section, "AutoOpenLockedContainersAndDoors", true,
                "高亮模式下交互上锁的箱子/门时自动尝试开锁（优先使用队友的锁具技能和钥匙）。");
            AutoUseVendingCoin = config.Bind(Section, "AutoUseVendingCoin", true,
                "高亮模式下点击汽水机时，直接使用背包中的核爆汽水硬币，无需装备到主手。");
        }

        public override void OnEnable()
        {
            var h = new Harmony(HarmonyId);
            int ok = 0, fail = 0;
            foreach (var type in new[]
                     {
                         typeof(ChestComponent_Use), typeof(DoorComponent_Use),
                         typeof(ChestComponent_OpenLockerAction_Do), typeof(ChestComponent_OpenLockerAction_DoTranspiler),
                         typeof(DoorComponent_OpenLockerAction_Do), typeof(DoorComponent_OpenLockerAction_DoTranspiler),
                         typeof(HandItemNode_Start)
                     })
            {
                try
                {
                    h.CreateClassProcessor(type).Patch();
                    ok++;
                }
                catch (Exception e)
                {
                    fail++;
                    SuitePlugin.Log.LogWarning("[World.InteractionAssist] patch failed " + type.Name + ": " + e.Message);
                }
            }
            SuitePlugin.Log.LogInfo("[World.InteractionAssist] loaded (autoOpen=" + AutoOpenLocked.Value
                + ", vendingCoin=" + AutoUseVendingCoin.Value + ", patches=" + ok + "/" + fail + ")");
        }

        public override void OnDisable()
        {
            Harmony.UnpatchID(HarmonyId);
        }
    }

    internal static class InteractionOpener
    {
        private static readonly FieldInfo SelectionModeField =
            typeof(PlayerSelection).GetField("_mode", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SelectionHighlightField =
            typeof(PlayerSelection).GetField("_highlightLoot", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static bool IsHighlightActive()
        {
            if (InputManager.GetKey(InputManager.Action.Highlight)) return true;
            try
            {
                var selection = Game.World?.Player?.Selection;
                if (selection == null) return false;
                if (SelectionHighlightField?.GetValue(selection) is bool highlight && !highlight) return false;
                if (SelectionModeField?.GetValue(selection) != null)
                {
                    int mode = Convert.ToInt32(SelectionModeField.GetValue(selection));
                    return mode == 0 || mode == 1;
                }
            }
            catch
            {
            }
            return false;
        }

        internal static bool Open(LockerComponent lockerComponent, ItemProto lockerKey, CharacterComponent character)
        {
            if (!InteractionAssistModule.AutoOpenLocked.Value) return true;
            if (!IsHighlightActive()) return true;
            if (!lockerComponent.gameObject.activeInHierarchy) return true;
            if (character.Character.Hallucinating.Level != ConditionLevel.Normal) return true;
            if (lockerComponent.locker.lockLevel == 0) return true;

            Item keyItem = null;
            if (lockerKey != null)
            {
                keyItem = (Item)lockerKey.CreateEntity();
                if (character.Character.HasItem(keyItem)) return true;
            }

            int maxLockpick = character.Character.Stats.Lockpick;
            foreach (CharacterComponent teammate in Game.World.GetAllTeammates())
            {
                if (keyItem != null && teammate.Character.HasItem(keyItem))
                {
                    lockerComponent.Use(teammate);
                    return false;
                }
                int teammateLockpick = teammate.Character.Stats.Lockpick;
                if (teammate.IsHuman() && teammate.Character.Hallucinating.Level == ConditionLevel.Normal &&
                    maxLockpick < teammateLockpick)
                {
                    character = teammate;
                    maxLockpick = teammateLockpick;
                }
            }

            character.Lockpick(lockerComponent);
            return false;
        }
    }

    [HarmonyPatch(typeof(ChestComponent), nameof(ChestComponent.Use))]
    internal sealed class ChestComponent_Use
    {
        public static bool Prefix(ChestComponent __instance, CharacterComponent character)
        {
            return InteractionOpener.Open(__instance, __instance.chest.Prototype.lockerKey, character);
        }
    }

    [HarmonyPatch(typeof(DoorComponent), nameof(DoorComponent.Use))]
    internal sealed class DoorComponent_Use
    {
        public static bool Prefix(DoorComponent __instance, CharacterComponent character)
        {
            return InteractionOpener.Open(__instance, __instance.door.Prototype.lockerKey, character);
        }
    }

    [HarmonyPatch]
    internal sealed class ChestComponent_OpenLockerAction_Do
    {
        private const string FakeName = "ChestComponent_OpenLockerAction_Do.Fake";
        private static readonly Type Type = typeof(ChestComponent).RequireNestedType("OpenLockerAction");
        private static readonly FieldInfo TargetField = Type.RequireInstanceField("target");

        private static MethodBase TargetMethod() => Type.RequireInstanceMethod("Do");

        public static void Prefix(object __instance)
        {
            ChestComponent component = (ChestComponent)TargetField.GetValue(__instance);
            if (component.chest.lockLevel != 0 && component.chest.Prototype.lockerKey == null)
            {
                ItemProto fake = ScriptableObject.CreateInstance<ItemProto>();
                fake.name = FakeName;
                component.chest.Prototype.lockerKey = fake;
            }
        }
    }

    [HarmonyPatch]
    internal sealed class ChestComponent_OpenLockerAction_DoTranspiler
    {
        private static MethodBase TargetMethod()
        {
            return typeof(ChestComponent).RequireNestedType("OpenLockerAction")
                .RequireSingleNestedType().RequireInstanceMethod("<Do>b__0");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var hasItem = typeof(Character).RequireInstanceMethod(nameof(Character.HasItem));
            var hasItemInHand = typeof(Character).RequireInstanceMethod(nameof(Character.HasItemInHand));
            var createEntity = typeof(EntityProto).RequireInstanceMethod(nameof(EntityProto.CreateEntity));
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Callvirt && instruction.operand is MethodInfo target &&
                    target == hasItemInHand)
                {
                    yield return new CodeInstruction(OpCodes.Callvirt, createEntity);
                    yield return new CodeInstruction(OpCodes.Callvirt, hasItem);
                }
                else
                {
                    yield return instruction;
                }
            }
        }
    }

    [HarmonyPatch]
    internal sealed class DoorComponent_OpenLockerAction_Do
    {
        private const string FakeName = "DoorComponent_OpenLockerAction_Do.Fake";
        private static readonly Type Type = typeof(DoorComponent).RequireNestedType("OpenLockerAction");
        private static readonly FieldInfo TargetField = Type.RequireInstanceField("target");

        private static MethodBase TargetMethod() => Type.RequireInstanceMethod("Do");

        public static void Prefix(object __instance)
        {
            DoorComponent component = (DoorComponent)TargetField.GetValue(__instance);
            if (component.door.lockLevel != 0 && component.door.Prototype.lockerKey == null)
            {
                ItemProto fake = ScriptableObject.CreateInstance<ItemProto>();
                fake.name = FakeName;
                component.door.Prototype.lockerKey = fake;
            }
        }
    }

    [HarmonyPatch]
    internal sealed class DoorComponent_OpenLockerAction_DoTranspiler
    {
        private static MethodBase TargetMethod()
        {
            return typeof(DoorComponent).RequireNestedType("OpenLockerAction")
                .RequireSingleNestedType().RequireInstanceMethod("<Do>b__0");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var hasItem = typeof(Character).RequireInstanceMethod(nameof(Character.HasItem));
            var hasItemInHand = typeof(Character).RequireInstanceMethod(nameof(Character.HasItemInHand));
            var createEntity = typeof(EntityProto).RequireInstanceMethod(nameof(EntityProto.CreateEntity));
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Callvirt && instruction.operand is MethodInfo target &&
                    target == hasItemInHand)
                {
                    yield return new CodeInstruction(OpCodes.Callvirt, createEntity);
                    yield return new CodeInstruction(OpCodes.Callvirt, hasItem);
                }
                else
                {
                    yield return instruction;
                }
            }
        }
    }

    [HarmonyPatch(typeof(HandItemNode), nameof(HandItemNode.Start))]
    internal sealed class HandItemNode_Start
    {
        private static readonly MethodInfo DoneMethod =
            AccessTools.Method(typeof(StateNode), "Done", new[] { typeof(int) });

        public static bool Prefix(HandItemNode __instance)
        {
            if (!InteractionAssistModule.AutoUseVendingCoin.Value) return true;
            if (!InteractionOpener.IsHighlightActive()) return true;
            try
            {
                Item required = __instance.item;
                if (required == null) return true;
                ItemProto proto = required.Prototype;
                if (proto == null || !string.Equals(proto.name, "KvasCoin", StringComparison.OrdinalIgnoreCase))
                    return true;
                PlayerControl playerControl = Game.World?.Player;
                Character player = playerControl?.CharacterComponent?.Character;
                if (player == null) return true;
                Item[] mainItems = player.MainItem;
                int index = player.MainItemIndex;
                if (mainItems != null && index >= 0 && index < mainItems.Length &&
                    mainItems[index] != null && mainItems[index].Prototype == proto)
                    return true;
                Item owned = player.Inventory?.FindSame(proto);
                if (owned == null || owned.Count <= 0) return true;
                DoneMethod?.Invoke(__instance, new object[] { 0 });
                return false;
            }
            catch
            {
                return true;
            }
        }
    }
}
