using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor
{
    /// <summary>
    /// The installed PICO app (an arm64 Android APK through OpenXR) from this same project. Nothing here runs by itself:
    /// the menu items are for a Unity that has Android Build Support and the PICO plug-in, in the order of
    /// <c>NimbleFox/Headset/NATIVE-PICO.md</c>. Only Android settings change; the browser build's settings stay as they are.
    /// </summary>
    public static class NativePicoBuild
    {
        const string Menu = "Tools/Market/Native PICO/";
        /// <summary>A stand-in app ID: the creator's own reverse-domain ID goes here before the app is submitted.</summary>
        public const string AppId = "com.peekaplate.nightmarket";
        public const string ApkPath = "Builds/PICO/Peekaplate.apk";
        static readonly string[] OpenXrPackages = { "com.unity.xr.management", "com.unity.xr.openxr" };
        /// <summary>PICO's own plug-ins (from PICO's developer site): the Integration SDK, or its OpenXR plug-in.</summary>
        static readonly string[] PicoPackages = { "com.unity.xr.picoxr", "com.unity.xr.openxr.picoxr" };

        [MenuItem(Menu + "1. Check setup")]
        public static string Check()
        {
            var sb = new StringBuilder("Peekaplate native PICO setup\n");
            void Line(bool ok, string what) => sb.Append(ok ? "  [ok]   " : "  [todo] ").Append(what).Append('\n');

            Line(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android),
                "Android Build Support module (with OpenJDK and Android SDK & NDK) for Unity " + Application.unityVersion);
            foreach (var id in OpenXrPackages) Line(Installed(id), "package " + id);
            Line(PicoPackages.Any(Installed), "PICO plug-in package (" + string.Join(" or ", PicoPackages) + ")");
            Line(EditorBuildSettings.TryGetConfigObject("com.unity.xr.management.loader_settings", out Object _),
                "XR Plug-in Management settings exist (Project Settings > XR Plug-in Management)");

            var android = NamedBuildTarget.Android;
            Line(PlayerSettings.GetScriptingBackend(android) == ScriptingImplementation.IL2CPP, "IL2CPP scripting backend");
            Line(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64, "ARM64 only");
            Line(PlayerSettings.Android.minSdkVersion >= AndroidSdkVersions.AndroidApiLevel29, "minimum API level 29 or higher");
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            Line(!PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) && apis.Length > 0 && apis[0] == GraphicsDeviceType.OpenGLES3,
                "OpenGL ES 3 graphics API");
            Line(PlayerSettings.GetApplicationIdentifier(android) != "" && !PlayerSettings.GetApplicationIdentifier(android).Contains("DefaultCompany"),
                "app ID set (now: " + PlayerSettings.GetApplicationIdentifier(android) + ")");
            sb.Append("  [hand] In XR Plug-in Management > Android: tick the PICO loader (or OpenXR with PICO's feature group),\n")
              .Append("         stereo render mode Multi Pass, and run its Project Validation fixes.\n");
            var text = sb.ToString();
            Debug.Log(text);
            return text;
        }

        [MenuItem(Menu + "2. Add Unity OpenXR packages")]
        public static void AddPackages()
        {
            Client.AddAndRemove(OpenXrPackages.Where(id => !Installed(id)).ToArray());
            Debug.Log("Peekaplate: adding " + string.Join(", ", OpenXrPackages) + ". Add PICO's plug-in from its downloaded folder with Package Manager > + > Add package from disk.");
        }

        [MenuItem(Menu + "3. Apply Android settings")]
        public static void ApplyAndroidSettings()
        {
            var android = NamedBuildTarget.Android;
            var id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id.Contains("DefaultCompany")) PlayerSettings.SetApplicationIdentifier(android, AppId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // PICO OpenXR on the target headset requires a valid Vulkan graphics binding.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            // The game makes no network requests: no internet permission in the app.
            PlayerSettings.Android.forceInternetPermission = false;
            var picoIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Resources/Art/icons/icon_peekaplate.png");
            if (picoIcon != null)
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { picoIcon }, IconKind.Application);
            AssetDatabase.SaveAssets();
            Debug.Log("Peekaplate: Android settings applied.\n" + Check());
        }

        [MenuItem(Menu + "4. Build arm64 APK")]
        public static void BuildApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("Peekaplate: this Unity has no Android Build Support module, so it can't build an APK.\n" + Check());
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            EditorUserBuildSettings.buildAppBundle = false;
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            if (s.result == BuildResult.Succeeded)
                Debug.Log("Peekaplate: built " + ApkPath + " (" + s.totalSize / (1024 * 1024) + " MB). Install it with: adb install -r " + ApkPath);
            else
                Debug.LogError("Peekaplate: the APK build " + s.result + " with " + s.totalErrors + " errors.");
        }

        static bool Installed(string id) => UnityEditor.PackageManager.PackageInfo.FindForPackageName(id) != null;
    }
}
