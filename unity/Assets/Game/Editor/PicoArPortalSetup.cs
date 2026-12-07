using ByteDance.PICO.XR;
using ByteDance.PICO.XR.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

namespace Game.Editor
{
    /// <summary>One-time PICO XR and video-see-through setup for the market scene.</summary>
    public static class PicoArPortalSetup
    {
        [MenuItem("Tools/Market/Native PICO/5. Configure PICO AR portal")]
        public static void Configure()
        {
            const string marketScenePath = "Assets/Game/Scenes/Market.unity";
            var scene = SceneManager.GetActiveScene();
            if (scene.path != marketScenePath)
                scene = EditorSceneManager.OpenScene(marketScenePath, OpenSceneMode.Single);
            var origin = PXR_Utils.CheckAndCreateXROrigin();
            var camera = PXR_Utils.GetMainCameraForXROrigin();

            AssignPicoLoader();

            var cameraEffectType = System.Type.GetType("ByteDance.PICO.XR.PXR_CameraEffectBlock, ByteDance.PICO.XR");
            if (cameraEffectType != null && origin.GetComponent(cameraEffectType) == null)
                origin.AddComponent(cameraEffectType);

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0, 0, 0, 0);
            var config = PXR_ProjectSetting.GetProjectConfig();
            config.videoSeeThrough = true;
            config.stageMode = false;
            var androidDefines = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
            if (androidDefines.IndexOf("ENABLE_PICO_OPENXR_SDK", System.StringComparison.Ordinal) < 0)
                PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, androidDefines + ";ENABLE_PICO_OPENXR_SDK");
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            var picoSettings = PXR_Settings.GetSettings();
            if (picoSettings == null)
            {
                picoSettings = ScriptableObject.CreateInstance<PXR_Settings>();
                AssetDatabase.CreateAsset(picoSettings, "Assets/PXR_Settings.asset");
                EditorBuildSettings.AddConfigObject("ByteDance.PICO.XR.Settings", picoSettings, true);
            }
            picoSettings.appMode = PXR_Settings.AppMode.XR;
            picoSettings.stereoRenderingModeAndroid = PXR_Settings.StereoRenderingModeAndroid.MultiPass;
            EditorUtility.SetDirty(picoSettings);
            PXR_ProjectSetting.SaveAssets();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Peekaplate: configured PICO XR loader, tracked XR Origin, and video see-through for the AR portal.");
        }

        static void AssignPicoLoader()
        {
            var settings = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
            XRGeneralSettingsPerBuildTarget buildTargetSettings = null;
            foreach (var guid in settings)
            {
                buildTargetSettings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid));
                if (buildTargetSettings != null) break;
            }

            if (buildTargetSettings == null)
            {
                buildTargetSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(buildTargetSettings, "Assets/XRGeneralSettingsPerBuildTarget.asset");
            }

            var general = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (general == null)
            {
                general = ScriptableObject.CreateInstance<XRGeneralSettings>();
                AssetDatabase.AddObjectToAsset(general, buildTargetSettings);
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                AssetDatabase.AddObjectToAsset(manager, buildTargetSettings);
                general.Manager = manager;
                buildTargetSettings.SetSettingsForBuildTarget(BuildTargetGroup.Android, general);
            }

            general.InitManagerOnStart = true;
            general.Manager.automaticLoading = true;
            general.Manager.automaticRunning = true;

            while (general.Manager.activeLoaders.Count > 0)
                XRPackageMetadataStore.RemoveLoader(general.Manager, general.Manager.activeLoaders[0].GetType().FullName, BuildTargetGroup.Android);

            if (!XRPackageMetadataStore.AssignLoader(general.Manager, typeof(PXR_Loader).FullName, BuildTargetGroup.Android))
                throw new UnityException("Could not assign the PICO XR loader. Check PICO XR package installation.");

            EditorUtility.SetDirty(buildTargetSettings);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(general.Manager);
            AssetDatabase.SaveAssets();
        }
    }
}
