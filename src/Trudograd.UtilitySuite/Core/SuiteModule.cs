using BepInEx.Configuration;
using BepInEx.Logging;

namespace Trudograd.UtilitySuite
{
    /// <summary>
    /// Base class for a feature module. One module = one config section = one Harmony ID.
    /// </summary>
    public abstract class SuiteModule
    {
        /// <summary>Configuration section, e.g. Interface.CurrencyDisplay.</summary>
        public abstract string Section { get; }

        /// <summary>Human-readable display name.</summary>
        public abstract string DisplayName { get; }

        /// <summary>Harmony ID used by this module only.</summary>
        public string HarmonyId => "Trudograd.UtilitySuite." + Section;

        public ConfigEntry<bool> Enabled { get; private set; }

        protected static ManualLogSource Log => SuitePlugin.Log;

        public void BindConfig(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true,
                "是否启用「" + DisplayName + "」模块。关闭后本模块的补丁会被卸载，不影响其他模块。");
        }

        /// <summary>Bind non-toggle module options into the main config section.</summary>
        public virtual void BindOptions(ConfigFile config) { }

        /// <summary>Called only while enabled. Must be idempotent if called again.</summary>
        public abstract void OnEnable();

        /// <summary>Called on disable/dispose. Must remove all patches/state created by OnEnable.</summary>
        public abstract void OnDisable();

        /// <summary>Optional per-frame callback; guarded by ModuleManager.</summary>
        public virtual void OnUpdate() { }
    }
}
