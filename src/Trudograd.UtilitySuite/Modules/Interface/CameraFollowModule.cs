using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    public sealed class CameraFollowModule : SuiteModule
    {
        public override string Section => "Interface.CameraFollow";
        public override string DisplayName => "镜头跟随";

        internal static ConfigEntry<bool> ToggleFollow;
        private readonly UnityEngine.Events.UnityAction<Scene, LoadSceneMode> _sceneLoaded;

        public CameraFollowModule()
        {
            _sceneLoaded = (s, m) => CameraFollowPatches.ResetCameraToggle();
        }

        public override void BindOptions(ConfigFile config)
        {
            ToggleFollow = config.Bind(Section, "ToggleFollow", true,
                "true = 按一下跟随键切换镜头跟随；false = 原版按住跟随。");
        }

        public override void OnEnable()
        {
            CameraFollowPatches.InstallCameraFollow(new Harmony(HarmonyId));
            SceneManager.sceneLoaded += _sceneLoaded;
            CameraFollowPatches.ResetCameraToggle();
            SuitePlugin.Log.LogInfo("[Interface.CameraFollow] loaded (toggle=" + ToggleFollow.Value + ")");
        }

        public override void OnDisable()
        {
            SceneManager.sceneLoaded -= _sceneLoaded;
            Harmony.UnpatchID(HarmonyId);
        }
    }

    internal static class CameraFollowPatches
    {
        private static bool _cameraFollowEnabled;
        private static int _lastToggleFrame = -1;
        private static readonly FieldInfo CamMovingField =
            AccessTools.Field(typeof(CameraControl), "camMoving");

        internal static void ResetCameraToggle()
        {
            _cameraFollowEnabled = false;
            _lastToggleFrame = -1;
        }

        internal static void InstallCameraFollow(Harmony h)
        {
            var mi = AccessTools.Method(typeof(PlayerControl), "get_CameraAlwaysSnap");
            if (mi == null)
            {
                SuitePlugin.Log.LogWarning("找不到 PlayerControl.get_CameraAlwaysSnap");
                return;
            }
            h.Patch(mi, postfix: new HarmonyMethod(typeof(CameraFollowPatches), nameof(Postfix)));
        }

        public static void Postfix(ref bool __result)
        {
            if (__result)
            {
                ClearCameraMoving();
                return;
            }

            if (CameraFollowModule.ToggleFollow.Value)
            {
                if (InputManager.GetKeyDown(InputManager.Action.Cam2Player) && _lastToggleFrame != Time.frameCount)
                {
                    _lastToggleFrame = Time.frameCount;
                    _cameraFollowEnabled = !_cameraFollowEnabled;
                }

                if (_cameraFollowEnabled)
                {
                    __result = true;
                    ClearCameraMoving();
                }
            }
            else if (InputManager.GetKey(InputManager.Action.Cam2Player))
            {
                __result = true;
                ClearCameraMoving();
            }
        }

        private static void ClearCameraMoving()
        {
            CameraControl camera = Game.World != null ? Game.World.cameraControl : null;
            if (camera != null && CamMovingField != null)
                CamMovingField.SetValue(camera, false);
        }
    }
}
