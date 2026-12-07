using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor
{
    /// <summary>Creates the market's TextMesh Pro font assets from the package's OFL fonts.</summary>
    [InitializeOnLoad]
    public static class MarketFontSetup
    {
        const string FontDir = "Assets/Game/Features/Market/Content/Fonts/";
        const string OutDir = "Assets/Game/Features/Market/Content/Resources/Market/Fonts/";
        const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        static MarketFontSetup()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.delayCall += Run;
        }

        [MenuItem("Tools/Market/Rebuild Fonts")]
        public static void Rebuild()
        {
            AssetDatabase.DeleteAsset(OutDir + "Jersey10 SDF.asset");
            AssetDatabase.DeleteAsset(OutDir + "Jersey20 SDF.asset");
            Run();
        }

        static void Run()
        {
            if (!File.Exists(SettingsPath))
            {
                AssetDatabase.importPackageCompleted += OnImported;
                AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
                return;
            }
            Directory.CreateDirectory(OutDir);
            var display = Make("jersey-10/Jersey10-Regular.ttf", "Jersey10 SDF");
            Make("jersey-20/Jersey20-Regular.ttf", "Jersey20 SDF");
            // The receipt look's faces (NimbleFox/UI/DESIGN.md): Handjet Print for display, VT323 Receipt for body.
            Make("../../../../../UI/Fonts/HandjetPrint-Bold.ttf", "HandjetPrint-Bold SDF");
            Make("../../../../../UI/Fonts/VT323Receipt-Regular.ttf", "VT323Receipt-Regular SDF");
            if (display != null)
            {
                var so = new SerializedObject(TMP_Settings.instance);
                var prop = so.FindProperty("m_defaultFontAsset");
                if (prop != null && prop.objectReferenceValue == null)
                {
                    prop.objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OutDir + "Jersey20 SDF.asset");
                    so.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                }
            }
        }

        static void OnImported(string name)
        {
            AssetDatabase.importPackageCompleted -= OnImported;
            EditorApplication.delayCall += Run;
        }

        static TMP_FontAsset Make(string source, string name)
        {
            var path = OutDir + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(source.StartsWith("../") ? "Assets/UI/Fonts/" + Path.GetFileName(source) : FontDir + source);
            if (ttf == null) return null;
            var font = TMP_FontAsset.CreateFontAsset(ttf, 90, 14, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            font.name = name;
            AssetDatabase.CreateAsset(font, path);
            font.atlasTextures[0].name = name + " Atlas";
            font.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            font.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~é’–—…·×−");

            var outline = new Material(font.material) { name = name + " Outline" };
            outline.EnableKeyword("OUTLINE_ON");
            outline.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
            outline.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
            outline.SetColor(ShaderUtilities.ID_OutlineColor, name.StartsWith("Jersey") ? new Color32(0x1e, 0x10, 0x12, 255) : new Color32(0x0b, 0x09, 0x18, 255));
            AssetDatabase.CreateAsset(outline, OutDir + name + " Outline.mat");

            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }
    }
}
