using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Trudograd.UtilitySuite.Modules.Interface;
using Trudograd.UtilitySuite.Modules.InventorySystem;
using Trudograd.UtilitySuite.Modules.Equipment;
using Trudograd.UtilitySuite.Modules.CharacterProgression;
using Trudograd.UtilitySuite.Modules.Economy;
using Trudograd.UtilitySuite.Modules.World;
using Trudograd.UtilitySuite.Modules.Minigames;
using UnityEngine;

namespace Trudograd.UtilitySuite
{
    [BepInPlugin(PluginGuid, "Trudograd Utility Suite", Version)]
    public class SuitePlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.julian.trudogradutilitysuite";
        public const string Version = "0.2.0";

        internal static SuitePlugin Instance;
        internal static ManualLogSource Log;
        private ModuleManager _modules;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            Log.LogInfo("Trudograd Utility Suite " + Version + " starting");

            var config = new ConfigFile(
                Path.Combine(Paths.ConfigPath, "TrudogradUtilitySuite.cfg"),
                true,
                Info.Metadata);

            _modules = new ModuleManager(config);
            RegisterModules(_modules);
            _modules.InitializeAll();
        }

        private static void RegisterModules(ModuleManager modules)
        {
            // Interface
            modules.Add(new CurrencyDisplayModule());
            modules.Add(new SkillStepAdjustmentModule());
            modules.Add(new ConsoleShortcutModule());
            modules.Add(new HighlightEnhancementsModule());
            modules.Add(new DialogueCheckDisplayModule());
            modules.Add(new CameraFollowModule());

            // Inventory
            modules.Add(new QuickItemTransferModule());
            modules.Add(new ItemValueTooltipModule());

            // Equipment
            modules.Add(new PowerArmorFuelModule());

            // Character
            modules.Add(new BeastTongueTraitModule());

            // Economy
            modules.Add(new TraderTuningModule());

            // World
            modules.Add(new InteractionAssistModule());

            // Minigames
            modules.Add(new BombaganTweaksModule());
        }

        private void Update()
        {
            _modules?.Update();
        }

        private void OnDestroy()
        {
            _modules?.DisposeAll();
        }
    }
}
