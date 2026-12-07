using System.IO;
using UnityEditor.Android;

namespace Game.Editor
{
    /// <summary>
    /// Unity's generated unityLibrary/src/main/AndroidManifest.xml hard-codes the player
    /// Activity's android:hardwareAccelerated="false", which hangs PICO's video see-through
    /// passthrough on the splash screen. Neither Assets/Plugins/Android/AndroidManifest.xml nor
    /// the "Custom Main Manifest" player setting reaches this generated file, so it's patched
    /// directly after Unity exports the Gradle project, before Gradle builds it.
    /// </summary>
    public class PicoManifestPostProcess : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifestPath = Path.Combine(path, "src/main/AndroidManifest.xml");
            if (!File.Exists(manifestPath)) return;
            var text = File.ReadAllText(manifestPath);
            var patched = text.Replace(
                "android:hardwareAccelerated=\"false\" android:launchMode=\"singleTask\" android:name=\"com.unity3d.player.UnityPlayerActivity\"",
                "android:hardwareAccelerated=\"true\" android:launchMode=\"singleTask\" android:name=\"com.unity3d.player.UnityPlayerActivity\"");
            if (patched != text) File.WriteAllText(manifestPath, patched);
        }
    }
}
