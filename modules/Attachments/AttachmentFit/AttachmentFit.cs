using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace AttachmentFit
{
    [BepInPlugin(GUID, "Attachment Fit Unlock", "2.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "com.julian.attachmentfit";

        public static ConfigEntry<bool> IgnoreWeaponFit;
        public static ConfigEntry<bool> ReplaceSameType;
        public static ConfigEntry<string> UnusedModeCTH;
        public static ConfigEntry<bool> Verbose;

        internal static BepInEx.Logging.ManualLogSource Log;

        void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("   " + Info.Metadata.Name);

            IgnoreWeaponFit = Config.Bind("General", "IgnoreWeaponFit", true,
                "true = 忽略「配件只能装在特定武器上」的限制，只保留「插槽类型必须与配件类型一致」。\n" +
                "false = 原版限制。");

            ReplaceSameType = Config.Bind("General", "ReplaceSameType", true,
                "true = 往已有配件的同类型插槽里装新配件时，自动把旧配件卸下并放回背包。\n" +
                "false = 不处理（原版会叠加多个同类型配件）。");

            UnusedModeCTH = Config.Bind("General", "UnusedModeCTH", "Compensate",
                new ConfigDescription(
                    "武器没有对应射击模式时，配件里模式专属的命中修正如何处理。\n" +
                    "Off        = 原版：修正照算，用不上的模式等于白给/白亏；\n" +
                    "Ignore     = 无法使用的模式修正一律不算（正负都去掉）；\n" +
                    "Convert    = 把无法使用的正向命中并入「非瞄准命中」；\n" +
                    "Compensate = 某个配件的加成用不上时，抵消它对非瞄准命中的扣除（推荐）。",
                    new AcceptableValueList<string>("Off", "Ignore", "Convert", "Compensate")));

            Verbose = Config.Bind("General", "Verbose", false,
                "输出详细日志（放行记录、替换记录），排查问题时改为 true。");

            try
            {
                var h = new Harmony(GUID);
                int ok = 0, total = 0;

                total++; if (Patch(h, typeof(WeaponModProto), "HasWeaponFit", new[] { typeof(WeaponProto) },
                        nameof(HasWeaponFitPostfix), null)) ok++;

                total++; if (Patch(h, typeof(AttachmentsHUD), "SetupAttachment", null,
                        nameof(SetupAttachmentPrefix), null)) ok++;

                total++; if (Patch(h, typeof(Weapon), "GetAttachmentsValue",
                        new[] { typeof(WeaponModProto.WeaponModifierType) },
                        nameof(GetAttachmentsValuePostfix), null)) ok++;

                Log.LogInfo("Attachment Fit Unlock 2.0.0 已加载（忽略适配：" + IgnoreWeaponFit.Value
                            + "，同类型替换：" + ReplaceSameType.Value
                            + "，模式修正：" + UnusedModeCTH.Value
                            + "，挂载 " + ok + "/" + total + "）。");
            }
            catch (Exception e)
            {
                Log.LogError("初始化失败：" + e);
            }
        }

        private static MethodInfo Method(string name)
        {
            return typeof(Plugin).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        }

        private static bool Patch(Harmony h, Type type, string name, Type[] args, string postfix, string prefix)
        {
            var mi = args == null ? AccessTools.Method(type, name) : AccessTools.Method(type, name, args);
            if (mi == null)
            {
                Log.LogWarning("找不到方法 " + type.Name + "." + name);
                return false;
            }
            h.Patch(mi,
                prefix: prefix == null ? null : new HarmonyMethod(Method(prefix)),
                postfix: postfix == null ? null : new HarmonyMethod(Method(postfix)));
            return true;
        }

        // ---------- 1) 解除武器适配限制 ----------
        private static void HasWeaponFitPostfix(WeaponProto __0, ref bool __result)
        {
            if (!IgnoreWeaponFit.Value || __result) return;

            __result = true;
            if (Verbose.Value)
                Log.LogInfo("[适配] 放行 → " + (__0 != null ? __0.name : "null"));
        }

        // ---------- 2) 同类型配件自动替换 ----------
        private static readonly FieldInfo WeaponField = AccessTools.Field(typeof(AttachmentsHUD), "_weapon");
        private static readonly FieldInfo ProviderField = AccessTools.Field(typeof(AttachmentsHUD), "_provider");
        private static readonly FieldInfo WeaponSlotField = AccessTools.Field(typeof(AttachmentsHUD), "_weaponSlot");
        private static readonly FieldInfo InstallsField = AccessTools.Field(typeof(Weapon), "installs");

        private static void SetupAttachmentPrefix(AttachmentsHUD __instance, Item __0)
        {
            if (!ReplaceSameType.Value) return;

            // 任何异常都不能打断原方法的安装流程
            try
            {
                var newMod = __0 as WeaponMod;
                if (newMod == null) return;
                var newProto = newMod.Prototype;
                if (newProto == null) return;

                var weapon = WeaponField != null ? WeaponField.GetValue(__instance) as Weapon : null;
                if (weapon == null) return;

                Item existing = weapon.GetInstall(newProto.ModType);
                if (existing == null) return;

                var oldMod = existing as WeaponMod;
                if (oldMod == null || oldMod.Prototype == null || oldMod.Prototype == newProto) return;

                Ammo leftover = weapon.RemoveInstall(oldMod.Prototype);

                var provider = ProviderField != null ? ProviderField.GetValue(__instance) as IAttachmentWindowProvider : null;
                var weaponSlot = WeaponSlotField != null ? WeaponSlotField.GetValue(__instance) as InventorySlot : null;

                if (provider != null)
                {
                    provider.DropItemToBackpack(existing, weaponSlot);
                    if (leftover != null) provider.DropItemToBackpack(leftover, weaponSlot);
                }

                if (Verbose.Value)
                    Log.LogInfo("[替换] 卸下 " + oldMod.Prototype.name + " → 装 " + newProto.name);
            }
            catch (Exception e)
            {
                Log.LogWarning("[替换] 跳过（异常）：" + e.GetType().Name + " " + e.Message);
            }
        }

        // ---------- 3) 模式专属命中修正的处理 ----------
        private static WeaponModProto[] Installs(Weapon w)
        {
            return InstallsField != null ? InstallsField.GetValue(w) as WeaponModProto[] : null;
        }

        private static int Sum(Weapon w, WeaponModProto.WeaponModifierType t)
        {
            var arr = Installs(w);
            if (arr == null) return 0;

            int sum = 0;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] != null) sum += arr[i].GetValue(t);
            return sum;
        }

        private static void GetAttachmentsValuePostfix(Weapon __instance,
                                                       WeaponModProto.WeaponModifierType __0,
                                                       ref int __result)
        {
            string mode = UnusedModeCTH.Value;
            if (mode == "Off" || __instance == null) return;

            var proto = __instance.Prototype;
            if (proto == null) return;

            bool hasAim = proto.Aimed.AP > 0;
            bool hasBurst = proto.Burst.AP > 0;

            switch (__0)
            {
                case WeaponModProto.WeaponModifierType.AimCTH:
                case WeaponModProto.WeaponModifierType.LimbAimCTH:
                    if (!hasAim) __result = 0;
                    break;

                case WeaponModProto.WeaponModifierType.BurstCTH:
                    if (!hasBurst) __result = 0;
                    break;

                case WeaponModProto.WeaponModifierType.NonAimCTH:
                    if (mode == "Convert")
                    {
                        int add = 0;
                        if (!hasAim)
                            add += Sum(__instance, WeaponModProto.WeaponModifierType.AimCTH)
                                 + Sum(__instance, WeaponModProto.WeaponModifierType.LimbAimCTH);
                        if (!hasBurst)
                            add += Sum(__instance, WeaponModProto.WeaponModifierType.BurstCTH);

                        if (add != 0) __result += add;
                    }
                    else if (mode == "Compensate" && (!hasAim || !hasBurst))
                    {
                        // 逐配件检查：这个配件的加成在这把枪上用不上时，
                        // 抵消它对「非瞄准命中」的扣分（只抵负值，不额外加正）。
                        var arr = Installs(__instance);
                        if (arr == null) break;

                        int refund = 0;
                        for (int i = 0; i < arr.Length; i++)
                        {
                            var m = arr[i];
                            if (m == null) continue;

                            int unused = 0;
                            if (!hasAim)
                                unused += m.GetValue(WeaponModProto.WeaponModifierType.AimCTH)
                                        + m.GetValue(WeaponModProto.WeaponModifierType.LimbAimCTH);
                            if (!hasBurst)
                                unused += m.GetValue(WeaponModProto.WeaponModifierType.BurstCTH);

                            if (unused <= 0) continue;

                            int nonAim = m.GetValue(WeaponModProto.WeaponModifierType.NonAimCTH);
                            if (nonAim < 0) refund += -nonAim;
                        }

                        if (refund != 0)
                        {
                            __result += refund;
                            if (Verbose.Value)
                                Log.LogInfo("[模式] 补偿非瞄准命中 +" + refund);
                        }
                    }
                    break;
            }
        }
    }
}
