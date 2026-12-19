using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ItemDuplicator
{
    [BepInPlugin(Guid, "Item Duplicator", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.julian.itemduplicator";
        public const string Version = "1.1.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enable;
        internal static ConfigEntry<int> Multiplier;
        internal static ConfigEntry<int> MaxCount;
        internal static ConfigEntry<KeyCode> IncreaseKey;
        internal static ConfigEntry<KeyCode> DecreaseKey;
        internal static ConfigEntry<bool> OnlyLeftButton;
        internal static ConfigEntry<bool> AllowDelete;
        internal static ConfigEntry<bool> Verbose;

        private static PropertyInfo _itemProp;
        private static int _hooks;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            Enable = Config.Bind("Main", "Enable", true, "启用物品数量修改。");
            Multiplier = Config.Bind("Main", "Multiplier", 2,
                new ConfigDescription("PgUp 时把数量乘以这个数（2 就是翻倍）。", new AcceptableValueRange<int>(2, 100)));
            MaxCount = Config.Bind("Main", "MaxCount", 999999,
                "数量上限，防止溢出。");
            IncreaseKey = Config.Bind("Main", "IncreaseKey", KeyCode.PageUp,
                "增加数量的修饰键（按住 + 左键点击物品）：堆叠物 ×Multiplier，单个物品克隆。");
            DecreaseKey = Config.Bind("Main", "DecreaseKey", KeyCode.PageDown,
                "减少数量的修饰键：堆叠物减半，单个物品删除。");
            OnlyLeftButton = Config.Bind("Main", "OnlyLeftButton", true,
                "只响应鼠标左键。");
            AllowDelete = Config.Bind("Main", "AllowDelete", true,
                "允许 PgDn 删除单个物品（关闭后数量为 1 时不做任何事）。");
            Verbose = Config.Bind("Debug", "Verbose", false, "输出调试日志。");

            try
            {
                var slotType = AccessTools.TypeByName("InventorySlot");
                if (slotType == null) { Log.LogError("InventorySlot not found"); return; }

                _itemProp = AccessTools.Property(slotType, "Item");
                var harmony = new Harmony(Guid);

                var pfDown = typeof(Plugin).GetMethod(nameof(BeforeDown), BindingFlags.Static | BindingFlags.NonPublic);
                var mDown = AccessTools.GetDeclaredMethods(slotType).FirstOrDefault(x => x.Name == "OnPointerDown");
                if (mDown != null && pfDown != null)
                {
                    harmony.Patch(mDown, prefix: new HarmonyMethod(pfDown));
                    _hooks++;
                }

                Log.LogInfo("Item Duplicator " + Version + " loaded (hooks=" + _hooks + ")");
            }
            catch (Exception e)
            {
                Log.LogError("patch failed: " + e);
            }
        }

        private static bool Held(KeyCode k)
            => k != KeyCode.None && Input.GetKey(k);

        private static bool BeforeDown(object __instance, BaseEventData e)
        {
            if (!Enable.Value) return true;

            bool inc = Held(IncreaseKey.Value);
            bool dec = Held(DecreaseKey.Value);
            if (!inc && !dec) return true;

            var ped = e as PointerEventData;
            if (OnlyLeftButton.Value && (ped == null || ped.button != PointerEventData.InputButton.Left)) return true;

            try
            {
                var item = _itemProp?.GetValue(__instance, null) as Item;
                if (item == null || item.Count <= 0) return true;

                if (inc) return DoIncrease(item);
                return DoDecrease(item);
            }
            catch (Exception ex)
            {
                if (Verbose.Value) Log.LogWarning("change failed: " + ex.Message);
                return true;
            }
        }

        private static bool DoIncrease(Item item)
        {
            var before = item.Count;

            if (before <= 1)
            {
                // 不可堆叠物品（武器/护甲/配件）：克隆实体再放进背包
                var inventory = Game.World?.Player?.CharacterComponent?.Character?.Inventory;
                if (inventory == null) return true;

                for (int i = 1; i < Multiplier.Value; i++)
                {
                    var copy = item.Clone();
                    if (copy == null) break;
                    copy.Count = 1;
                    inventory.Add(copy, false);
                }

                if (Verbose.Value) Log.LogInfo("[数量] " + item.Prototype?.name + " ×" + Multiplier.Value);
            }
            else
            {
                var target = (long)before * Multiplier.Value;
                if (target > MaxCount.Value) target = MaxCount.Value;
                if (target <= before) return true;

                item.Count = (int)target;
                if (Verbose.Value) Log.LogInfo($"[数量] {before} → {item.Count}");
            }

            try { Game.World?.HUD?.Inventory?.InvalidateBackpack(); } catch { }
            return false;   // 吞掉这次点击，不触发移动/拖拽
        }

        private static bool DoDecrease(Item item)
        {
            var before = item.Count;

            if (before > 1)
            {
                item.Count = Math.Max(1, before / 2);
                if (Verbose.Value) Log.LogInfo($"[数量] {before} → {item.Count}");
            }
            else
            {
                if (!AllowDelete.Value) return true;

                var character = Game.World?.Player?.CharacterComponent?.Character;
                if (character == null) return true;

                bool ok = character.RemoveItem(item);
                if (!ok)
                {
                    var inv = character.Inventory;
                    ok = inv != null && inv.Remove(item);
                }
                if (!ok) return true;

                if (Verbose.Value) Log.LogInfo("[数量] 已删除 " + item.Prototype?.name);
            }

            try { Game.World?.HUD?.Inventory?.InvalidateBackpack(); } catch { }
            return false;
        }
    }
}
