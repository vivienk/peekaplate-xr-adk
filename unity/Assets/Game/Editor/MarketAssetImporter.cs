using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Applies the Peekaplate package's import settings to the market's art and audio.</summary>
    public sealed class MarketAssetImporter : AssetPostprocessor
    {
        const string Root = "Assets/Game/Features/Market/Content/Resources/Market/";

        /// <summary>The receipt look's UI parts (NimbleFox/UI/DESIGN.md), same names and borders as the package's.</summary>
        const string UiArt = "Assets/UI/Resources/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root) && !assetPath.StartsWith(UiArt)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.sRGBTexture = true;

            var isUi = assetPath.StartsWith(Root + "ui/") || assetPath.StartsWith(UiArt);
            importer.spritePixelsPerUnit = isUi ? 100 : 16;
            // The static street is composed at startup from these tile sheets.
            importer.isReadable = assetPath.Contains("/tiles/") || System.IO.Path.GetFileName(assetPath).StartsWith("tiles-");

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);

            if (isUi) importer.spriteBorder = BorderFor(System.IO.Path.GetFileNameWithoutExtension(assetPath));
        }

        static Vector4 BorderFor(string name)
        {
            // Unity order: left, bottom, right, top (PNG pixels), from the GDD parts table.
            if (name == "panel_cloth") return new Vector4(24, 32, 24, 24);
            if (name.StartsWith("flap_")) return new Vector4(24, 32, 24, 16);
            if (name == "rail_wood") return new Vector4(24, 0, 24, 0);
            if (name == "panel_holo") return new Vector4(20, 24, 20, 20);
            if (name == "btn_disabled") return new Vector4(20, 20, 20, 20);
            if (name.StartsWith("btn_")) return new Vector4(20, 24, 20, 20);
            if (name == "focus_ring") return new Vector4(20, 20, 20, 20);
            if (name == "chip" || name == "tag_sample") return new Vector4(16, 16, 16, 16);
            if (name == "tab_selected_mark") return new Vector4(16, 20, 16, 16);
            if (name == "keycap") return new Vector4(16, 24, 16, 16);
            if (name.StartsWith("code_slot")) return new Vector4(4, 12, 4, 4);
            if (name == "minimap_frame") return new Vector4(28, 32, 28, 28);
            return Vector4.zero;
        }

        // ---------- dish models (OBJ + MTL) ----------

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root + "models/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileUnits = false;
            importer.useFileScale = false;
            importer.addCollider = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importBlendShapes = false;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.animationType = ModelImporterAnimationType.None;
        }

        /// <summary>
        /// Carries the MTL values into the embedded material: _Color = Kd with alpha d, _Glossiness = Ns / 250, _Metallic holds Ks.
        /// The MTL beside the OBJ is read directly, so Ns and d survive the importer. At runtime the dish viewer moves these
        /// into its own lit portal material.
        /// </summary>
        void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!assetPath.StartsWith(Root + "models/")) return;
            var mtl = ReadMtl(System.IO.Path.ChangeExtension(assetPath, ".mtl"));
            var name = description.materialName;
            var kd = Color.white;
            float ns = 40f, ks = 0.4f, alpha = 1f;
            if (mtl.TryGetValue(name, out var v))
            {
                kd = new Color(v[0], v[1], v[2], 1);
                ks = v[3];
                ns = v[4];
                alpha = v[5];
            }
            else if (description.TryGetProperty("DiffuseColor", out Vector4 d)) kd = new Color(d.x, d.y, d.z, 1);
            material.shader = Shader.Find("Standard");
            material.SetColor("_Color", new Color(kd.r, kd.g, kd.b, alpha));
            material.SetFloat("_Glossiness", Mathf.Clamp01(ns / 250f));
            material.SetFloat("_Metallic", Mathf.Clamp01(ks));
            material.name = name;
        }

        /// <summary>Material name → [Kd r, g, b, Ks, Ns, d].</summary>
        static System.Collections.Generic.Dictionary<string, float[]> ReadMtl(string path)
        {
            var map = new System.Collections.Generic.Dictionary<string, float[]>();
            if (!System.IO.File.Exists(path)) return map;
            float[] cur = null;
            float F(string x) => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
            foreach (var raw in System.IO.File.ReadAllLines(path))
            {
                var p = raw.Trim().Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 2) continue;
                switch (p[0])
                {
                    case "newmtl": cur = new float[] { 1, 1, 1, 0.4f, 40, 1 }; map[p[1]] = cur; break;
                    case "Kd": if (cur != null && p.Length >= 4) { cur[0] = F(p[1]); cur[1] = F(p[2]); cur[2] = F(p[3]); } break;
                    case "Ks": if (cur != null) cur[3] = F(p[1]); break;
                    case "Ns": if (cur != null) cur[4] = F(p[1]); break;
                    case "d": if (cur != null) cur[5] = F(p[1]); break;
                }
            }
            return map;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (AudioImporter)assetImporter;
            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var s = importer.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            if (name == "mus-market") s.loadType = AudioClipLoadType.CompressedInMemory;
            else if (name.StartsWith("amb-") || name.EndsWith("-loop")) s.loadType = AudioClipLoadType.CompressedInMemory;
            else s.loadType = AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = s;
            importer.forceToMono = false;
        }
    }
}
