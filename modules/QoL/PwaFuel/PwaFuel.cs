using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PwaFuelService
{
    [BepInPlugin(Guid, "PWA Fuel Service", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.julian.pwafuel";
        public const string Version = "2.12.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> AutoRefuel;
        internal static ConfigEntry<bool> ShowMessage;
        internal static ConfigEntry<int> CheckIntervalSeconds;
        internal static ConfigEntry<float> MaxLitersPerRefill;
        internal static ConfigEntry<string> Priority;
        internal static ConfigEntry<string> ItemOrder;

        internal static ConfigEntry<bool> UseOil;
        internal static ConfigEntry<bool> UseAlcohol;
        internal static ConfigEntry<bool> UsePowder;
        internal static ConfigEntry<bool> UseWood;
        internal static ConfigEntry<bool> UsePaper;

        internal static ConfigEntry<string> OilProtos;
        internal static ConfigEntry<string> AlcoholProtos;
        internal static ConfigEntry<string> PowderProtos;
        internal static ConfigEntry<string> WoodProtos;
        internal static ConfigEntry<string> PaperProtos;

        internal static ConfigEntry<float> OilRate;
        internal static ConfigEntry<float> AlcoholRate;
        internal static ConfigEntry<float> PowderRate;
        internal static ConfigEntry<float> WoodRate;
        internal static ConfigEntry<float> PaperRate;
        internal static ConfigEntry<string> Overrides;

        internal static ConfigEntry<bool> Verbose;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            AutoRefuel = Config.Bind("Fuel", "AutoRefuel", true,
                "自动加油：穿着动力装甲且燃料耗尽（<1%）时，自动消耗背包里的油料补油（每次最多补 MaxLitersPerRefill 升，0=补满）。");
            ShowMessage = Config.Bind("Fuel", "ShowMessage", true,
                "自动加油后在左下角日志屏显示消耗了什么、补了多少升。");
            CheckIntervalSeconds = Config.Bind("Fuel", "CheckIntervalSeconds", 1,
                new ConfigDescription("自动补油检查间隔（游戏内秒，暂停时不计时）。默认 1 秒一次；调大更省但补油稍慢。",
                    new AcceptableValueRange<int>(1, 60)));
            MaxLitersPerRefill = Config.Bind("Fuel", "MaxLitersPerRefill", 3f,
                new ConfigDescription("每次检查最多补充的燃料升数（默认 3L）；0 = 不限制（补到满）。燃料按整件消耗，若下一件会超出剩余额度则停止本次补油，剩余额度留到下次检查。",
                    new AcceptableValueRange<float>(0f, 1000f)));
            Priority = Config.Bind("Fuel", "Priority", "oil,alcohol,powder,wood,paper",
                "补油时各类别的优先顺序，逗号分隔；只有启用的类别参与。");
            ItemOrder = Config.Bind("Fuel", "ItemOrder", "DiselOil,Petrol,Fuel,Flame_Fuel",
                "同一类别内部的消耗顺序，逗号分隔；未列出的物品排在最后。");

            UseOil = Config.Bind("Sources", "UseOil", true,
                "把油料（柴油/汽油/喷火弹药）算作燃料。这是原版唯一认可的燃料类型。");
            UseAlcohol = Config.Bind("Sources", "UseAlcohol", false, "扩展：把酒类算作燃料。");
            UsePowder = Config.Bind("Sources", "UsePowder", false, "扩展：把火药算作燃料。");
            UseWood = Config.Bind("Sources", "UseWood", false, "扩展：把木柴/玉米算作燃料。");
            UsePaper = Config.Bind("Sources", "UsePaper", false, "扩展：把纸张算作燃料。");

            OilProtos = Config.Bind("Protos", "Oil", "Fuel,DiselOil,Petrol,Flame_Fuel",
                "油料的物品原型名，逗号分隔。");
            AlcoholProtos = Config.Bind("Protos", "Alcohol", "Beer,Vodka,Moonshine,Portwine,WatermelonInfusion",
                "酒类的物品原型名。");
            PowderProtos = Config.Bind("Protos", "Powder", "Gun_Powder", "火药的物品原型名。");
            WoodProtos = Config.Bind("Protos", "Wood", "Wood,Corn", "木柴类的物品原型名。");
            PaperProtos = Config.Bind("Protos", "Paper", "Wastepaper,Bumf", "纸张类的物品原型名。");

            OilRate = Config.Bind("Rates", "OilPerUnit", 1f, "类别默认：每 1 件油料补充的升数。");
            AlcoholRate = Config.Bind("Rates", "AlcoholPerUnit", 0.2f, "类别默认：每 1 瓶酒补充的升数。");
            PowderRate = Config.Bind("Rates", "PowderPerUnit", 0.01f, "类别默认：每 1 份火药补充的升数。");
            WoodRate = Config.Bind("Rates", "WoodPerUnit", 0.2f, "类别默认：每 1 根木柴补充的升数。");
            PaperRate = Config.Bind("Rates", "PaperPerUnit", 0.035f, "类别默认：每 1 张纸补充的升数。");

            Overrides = Config.Bind("Rates", "Overrides",
                "DiselOil=1.0,Petrol=1.0,Fuel=0.075,Flame_Fuel=2.0,Moonshine=0.9,Vodka=0.6,Portwine=0.3,Beer=0.1,WatermelonInfusion=0.25,Gun_Powder=0.01,Wood=0.2,Corn=0.05,Wastepaper=0.035,Bumf=0.01",
                "按单件覆盖补油量（升），格式：原型名=升数，逗号分隔。优先于类别默认值。");

            Verbose = Config.Bind("Debug", "Verbose", false, "输出调试日志。");

            try
            {
                StartCoroutine(RefuelLoop());
                Log.LogInfo("PWA Fuel Service " + Version + " loaded");
            }
            catch (Exception e)
            {
                Log.LogError("start failed: " + e);
            }
        }

        private System.Collections.IEnumerator RefuelLoop()
        {
            // 用游戏时间计时：游戏暂停（timeScale=0）时等待不会推进，
            // 和原版燃料只在世界时间流逝时消耗的行为保持一致。
            // 每次等待后重新读取间隔配置，改配置无需重启即可生效。
            while (true)
            {
                int sec = Mathf.Clamp(CheckIntervalSeconds.Value, 1, 60);
                yield return new WaitForSeconds((float)sec);
                try { TryRefuelPlayer(); }
                catch (Exception e) { if (Verbose.Value) Log.LogWarning("auto refuel loop: " + e.Message); }
            }
        }

        // ---------- 类别与换算表 ----------

        private sealed class Kind
        {
            public string Name;
            public Func<bool> Enabled;
            public Func<string> Protos;
            public Func<float> Rate;
        }

        private static readonly Dictionary<string, string> _protoCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, float> _rateCache = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private static string _cacheKey;

        private static List<Kind> Kinds() => new List<Kind>
        {
            new Kind { Name = "oil",     Enabled = () => UseOil.Value,     Protos = () => OilProtos.Value,     Rate = () => OilRate.Value },
            new Kind { Name = "alcohol", Enabled = () => UseAlcohol.Value, Protos = () => AlcoholProtos.Value, Rate = () => AlcoholRate.Value },
            new Kind { Name = "powder",  Enabled = () => UsePowder.Value,  Protos = () => PowderProtos.Value,  Rate = () => PowderRate.Value },
            new Kind { Name = "wood",    Enabled = () => UseWood.Value,    Protos = () => WoodProtos.Value,    Rate = () => WoodRate.Value },
            new Kind { Name = "paper",   Enabled = () => UsePaper.Value,   Protos = () => PaperProtos.Value,   Rate = () => PaperRate.Value },
        };

        private static void Rebuild()
        {
            var key = string.Join("|", Kinds().Select(k => k.Name + ":" + k.Enabled() + ":" + k.Protos() + ":" + k.Rate()))
                      + "|" + Overrides.Value;
            if (key == _cacheKey) return;
            _cacheKey = key;

            _protoCache.Clear();
            _rateCache.Clear();

            foreach (var k in Kinds())
            {
                if (!k.Enabled()) continue;
                var rate = Mathf.Max(0.001f, k.Rate());
                foreach (var p in (k.Protos() ?? "").Split(','))
                {
                    var proto = p.Trim();
                    if (proto.Length == 0) continue;
                    _protoCache[proto] = k.Name;
                    _rateCache[proto] = rate;
                }
            }

            // 单件覆盖优先于类别默认值
            foreach (var part in (Overrides.Value ?? "").Split(','))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) continue;
                var name = kv[0].Trim();
                if (name.Length == 0) continue;
                if (!float.TryParse(kv[1].Trim(), out var liters) || liters <= 0f) continue;

                // 只覆盖已启用类别里的物品，避免关掉的类别被 Overrides 重新打开
                if (!_protoCache.ContainsKey(name)) continue;
                _rateCache[name] = liters;
            }
        }

        private static string ProtoKey(Item item)
        {
            var proto = item == null ? null : item.Prototype;
            return proto == null ? null : proto.name;
        }

        // ---------- 取值 ----------

        private static Character PlayerCharacter()
        {
            try { return Game.World?.Player?.CharacterComponent?.Character; }
            catch { return null; }
        }

        private static Entity ArmorEntity(PowerArmorSettings settings)
        {
            // AddFuel 里就是用 _character 写 PWA_Fuel，所以它一定是装甲实体
            return AccessTools.Field(typeof(PowerArmorSettings), "_character")?.GetValue(settings) as Entity;
        }

        private static System.Reflection.MethodInfo _fuelMethod;

        private static float FuelOf(PowerArmorSettings settings, Entity armor)
        {
            _fuelMethod ??= AccessTools.Method(typeof(PowerArmorSettings), "Fuel", new[] { typeof(Entity) });
            if (_fuelMethod == null) return -1f;
            return (float)_fuelMethod.Invoke(_fuelMethod.IsStatic ? null : settings, new object[] { armor });
        }

        private static void WriteHudLog(string message)
        {
            try
            {
                var world = Game.World;
                if (world == null) return;
                var hud = world.HUD;
                if (hud == null) return;
                var logField = AccessTools.Field(hud.GetType(), "Log");
                var gameLog = logField?.GetValue(hud);
                if (gameLog == null) return;
                var logMethod = AccessTools.GetDeclaredMethods(gameLog.GetType())
                    .FirstOrDefault(x => x.Name == "Log" && x.GetParameters().Length == 1
                                         && x.GetParameters()[0].ParameterType == typeof(string));
                logMethod?.Invoke(gameLog, new object[] { message });
            }
            catch (Exception e) { if (Verbose.Value) Log.LogWarning("[补油] 写日志失败: " + e.Message); }
        }

        // ---------- 自动补油 ----------

        internal static void TryRefuelPlayer()
        {
            if (!AutoRefuel.Value) return;

            try
            {
                // 没穿动力装甲时世界时间照常推进，此时不该动背包
                var character = PlayerCharacter();
                if (character == null || !character.HasPWA()) return;

                // 直接用玩家角色实体查/建设置对象（不依赖 armors 字典里可能过期的键）
                var settings = PowerArmorSettings.GetSettings(character);
                if (settings == null) return;

                var max = PowerArmorSettings.GetMaxFuel(character);
                var fuel = FuelOf(settings, character);
                if (max <= 0f || fuel < 0f) return;

                // 已去掉 30% 阈值：只在燃料耗尽（<1%）时才补油，
                // 避免离散补油在阈值边界反复触发。
                if (fuel > max * 0.01f) return;

                var inventory = character.Inventory;
                if (inventory == null) return;

                Rebuild();
                if (_protoCache.Count == 0) return;

                var kindOrder = (Priority.Value ?? "").Split(',').Select(x => x.Trim()).ToList();
                var itemOrder = (ItemOrder.Value ?? "").Split(',').Select(x => x.Trim()).ToList();
                var want = max - fuel;
                // 每次检查的补油上限（升）；0 表示补到满
                var limit = MaxLitersPerRefill.Value;
                if (limit > 0f && want > limit) want = limit;
                var consumed = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var consumedNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                float addedTotal = 0f;

                foreach (var kindName in kindOrder)
                {
                    if (want <= 0.001f) break;

                    var items = inventory.GetItems().ToList()
                        .Where(i => ProtoKey(i) != null
                                    && _protoCache.TryGetValue(ProtoKey(i), out var k)
                                    && k == kindName)
                        .OrderBy(i =>
                        {
                            var idx = itemOrder.FindIndex(x => string.Equals(x, ProtoKey(i), StringComparison.OrdinalIgnoreCase));
                            return idx < 0 ? int.MaxValue : idx;
                        })
                        .ThenBy(i => i.Count)
                        .ToList();

                    foreach (var item in items)
                    {
                        if (want <= 0.001f) break;

                        var proto = ProtoKey(item);
                        var per = _rateCache[proto];
                        if (per <= 0.0001f) continue;

                        // 同一叠可一次消耗多件，直到填满剩余预算或该叠用完
                        int fit = (int)Math.Floor((want + 0.001f) / per);
                        if (fit > item.Count) fit = item.Count;
                        if (fit <= 0) { want = 0f; break; }   // 下一件会超出剩余预算：停止本次补油

                        string disp = proto;
                        try
                        {
                            var cap = item.Prototype != null ? item.Prototype.Caption : null;
                            if (!string.IsNullOrEmpty(cap)) disp = cap;
                        }
                        catch { }

                        for (int k = 0; k < fit; k++)
                        {
                            if (item.Count > 1) item.Count--;
                            else inventory.Remove(item);

                            PowerArmorSettings.PWAAddFuel(character, per);
                            want -= per;
                            addedTotal += per;
                            consumed[proto] = consumed.TryGetValue(proto, out var cc) ? cc + 1 : 1;
                            consumedNames[proto] = disp;
                        }

                        if (Verbose.Value)
                            Log.LogInfo($"[补油] {proto}×{fit}（{kindName}）+{per * fit:0.00}L → {FuelOf(settings, character):0.00}/{max:0.0}L");
                    }
                }

                if (addedTotal > 0f && ShowMessage.Value)
                {
                    try
                    {
                        var nowFuel = FuelOf(settings, character);
                        var parts = consumed.Select(kv =>
                            (consumedNames.TryGetValue(kv.Key, out var dn) ? dn : kv.Key) + "×" + kv.Value);
                        var msg = "自动补油：消耗 " + string.Join("、", parts)
                                  + $"，燃料 +{addedTotal:0.##}L（{nowFuel:0.##}/{max:0.##}L）";
                        WriteHudLog(msg);
                    }
                    catch { }
                }

                if (addedTotal > 0f && want <= 0.001f)
                {
                    try { Game.World?.HUD?.Inventory?.InvalidateBackpack(); } catch { }
                }
            }
            catch (Exception e)
            {
                if (Verbose.Value) Log.LogWarning("auto refuel failed: " + e.Message);
            }
        }
    }

}
