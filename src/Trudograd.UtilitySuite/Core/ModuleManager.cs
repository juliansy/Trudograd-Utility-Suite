using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace Trudograd.UtilitySuite
{
    public sealed class ModuleManager
    {
        private readonly ConfigFile _config;
        private readonly List<SuiteModule> _modules = new List<SuiteModule>();
        private readonly Dictionary<SuiteModule, bool> _active = new Dictionary<SuiteModule, bool>();
        private readonly HashSet<SuiteModule> _failedUpdateLog = new HashSet<SuiteModule>();

        public ModuleManager(ConfigFile config)
        {
            _config = config;
        }

        public void Add(SuiteModule module)
        {
            _modules.Add(module);
            _active[module] = false;
            try
            {
                module.BindConfig(_config);
                module.BindOptions(_config);
                module.Enabled.SettingChanged += (_, __) => OnEnabledChanged(module);
            }
            catch (Exception e)
            {
                SuitePlugin.Log.LogError("[TUS] [" + module.Section + "] 配置绑定失败: " + e);
            }
        }

        public void InitializeAll()
        {
            int ok = 0, failed = 0, disabled = 0;
            foreach (var module in _modules)
            {
                try
                {
                    if (module.Enabled == null)
                    {
                        failed++;
                        continue;
                    }
                    if (!module.Enabled.Value)
                    {
                        disabled++;
                        SuitePlugin.Log.LogInfo("[TUS] [" + module.Section + "] disabled");
                        continue;
                    }
                    module.OnEnable();
                    _active[module] = true;
                    ok++;
                    SuitePlugin.Log.LogInfo("[TUS] [" + module.Section + "] enabled");
                }
                catch (Exception e)
                {
                    failed++;
                    _active[module] = false;
                    SuitePlugin.Log.LogError("[TUS] [" + module.Section + "] 初始化失败，已隔离: " + e);
                    SafeDisable(module);
                }
            }
            SuitePlugin.Log.LogInfo("[TUS] 启动摘要: 成功 " + ok + "，禁用 " + disabled + "，失败 " + failed);
        }

        private void OnEnabledChanged(SuiteModule module)
        {
            try
            {
                bool want = module.Enabled != null && module.Enabled.Value;
                bool active = _active.TryGetValue(module, out var a) && a;
                if (want == active) return;
                if (want)
                {
                    module.OnEnable();
                    _active[module] = true;
                    SuitePlugin.Log.LogInfo("[TUS] [" + module.Section + "] enabled (live)");
                }
                else
                {
                    SafeDisable(module);
                    _active[module] = false;
                    SuitePlugin.Log.LogInfo("[TUS] [" + module.Section + "] disabled (live)");
                }
            }
            catch (Exception e)
            {
                _active[module] = false;
                SuitePlugin.Log.LogError("[TUS] [" + module.Section + "] 切换失败，已隔离: " + e);
                SafeDisable(module);
            }
        }

        private static void SafeDisable(SuiteModule module)
        {
            try { module.OnDisable(); }
            catch (Exception e) { SuitePlugin.Log.LogError("[TUS] [" + module.Section + "] 卸载失败: " + e); }
            try { Harmony.UnpatchID(module.HarmonyId); }
            catch { }
        }

        public void Update()
        {
            foreach (var module in _modules)
            {
                if (!_active.TryGetValue(module, out var active) || !active) continue;
                try
                {
                    module.OnUpdate();
                    _failedUpdateLog.Remove(module);
                }
                catch (Exception e)
                {
                    if (_failedUpdateLog.Add(module))
                        SuitePlugin.Log.LogError("[TUS] [" + module.Section + "] Update 异常: " + e);
                }
            }
        }

        public void DisposeAll()
        {
            foreach (var module in _modules)
            {
                if (_active.TryGetValue(module, out var active) && active)
                    SafeDisable(module);
            }
        }
    }
}
