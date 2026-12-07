using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Market.Unity
{
    /// <summary>Loads the dishes' 3D models (package OBJ files) and the AR Portal pedestal with the portal's lit materials.</summary>
    public sealed class DishModels
    {
        const string Root = "Market/models/";
        // These are the two model names used by the last PICO build. The Unity
        // catalog still uses the original r1-1/r3-1 pipeline ids, so accept
        // either naming scheme when a Unity-imported prefab is supplied.
        static readonly Dictionary<string, string> PicoFeaturedModels = new Dictionary<string, string>
        {
            ["r1-1"] = "r1-1",
            ["r3-1"] = "r3-1",
        };

        // PICO's spatial viewer normalized both dishes to the same 27 cm
        // reference plate. Keep those dimensions when the same assets are
        // imported into Unity so the portal and native PICO viewer agree.
        const float RamenSourceHeight = 1.6762f;
        const float ThaiSourceHeight = 0.9811f;
        const float ReferencePlateHeight = 0.27f;
        readonly Material portal, glass, hologram;
        readonly Dictionary<(Material, int), Material> converted = new Dictionary<(Material, int), Material>();

        public DishModels(MarketArt art)
        {
            portal = Resources.Load<Material>("Market/Materials/DishPortal");
            glass = Resources.Load<Material>("Market/Materials/DishPortalGlass");
            hologram = Resources.Load<Material>("Market/Materials/DishHologram");
        }

        /// <summary>Instantiates the dish's model under <paramref name="parent"/> on <paramref name="layer"/>, pivot at its bottom centre (metres). Null when it fails to load.</summary>
        public GameObject Spawn(DishRecord dish, Transform parent, int layer) => LoadFirst(dish, parent, layer, 0);

        /// <summary>The same model with the see-through hologram material, for the Order Portal table.</summary>
        public GameObject SpawnHologram(DishRecord dish, Transform parent, int layer) => LoadFirst(dish, parent, layer, 2);

        /// <summary>
        /// Returns the portal scale used by the PICO build for its two featured
        /// dishes. Other catalog entries retain their existing previewScale.
        /// </summary>
        public float PortalScale(DishRecord dish)
        {
            if (dish == null) return 1f;
            if (dish.Id == "r1-1") return ReferencePlateHeight / RamenSourceHeight;
            if (dish.Id == "r3-1") return ReferencePlateHeight / ThaiSourceHeight;
            return dish.XrScale > 0 ? dish.XrScale : 1f;
        }

        /// <summary>Instantiates the portal pedestal (top surface at y = 0.04 m).</summary>
        public GameObject SpawnPedestal(Transform parent, int layer) => Load(Root + "portal-pedestal", parent, layer, 0);

        /// <summary>
        /// The record's <c>xr.model</c> (e.g. assets/models/dishes/&lt;id&gt;.obj) as a Resources path. The dish models come from the
        /// creator's own 3D pipeline: a model file dropped at that path (any format Unity imports) shows up; until then the portal
        /// shows the dish art.
        /// </summary>
        static string ModelPath(DishRecord dish)
        {
            if (dish == null || string.IsNullOrEmpty(dish.Xr)) return null;
            var p = dish.Xr.Replace("assets/", "");
            var dot = p.LastIndexOf('.');
            return "Market/" + (dot > p.LastIndexOf('/') ? p.Substring(0, dot) : p);
        }

        static IEnumerable<string> ModelPaths(DishRecord dish)
        {
            var original = ModelPath(dish);
            if (!string.IsNullOrEmpty(original)) yield return original;
            if (dish != null && PicoFeaturedModels.TryGetValue(dish.Id, out var picoName))
                yield return Root + "dishes/" + picoName;
        }

        GameObject LoadFirst(DishRecord dish, Transform parent, int layer, int mode)
        {
            foreach (var path in ModelPaths(dish))
            {
                var go = Load(path, parent, layer, mode);
                if (go != null) return go;
            }
            return null;
        }

        GameObject Load(string path, Transform parent, int layer, int mode)
        {
            if (path == null) return null;
            var prefab = Resources.Load<GameObject>(path);
            // glTFast can expose the imported scene under a generated child name
            // rather than the source file name. Search the dish resource folder as
            // a second route so the native PICO GLB build is not lost at runtime.
            if (prefab == null)
            {
                var name = path.Substring(path.LastIndexOf('/') + 1);
                var candidates = Resources.LoadAll<GameObject>(Root + "dishes");
                for (var i = 0; i < candidates.Length; i++)
                {
                    var candidate = candidates[i];
                    if (candidate != null && (candidate.name == name || candidate.name.StartsWith(name + "_")))
                    {
                        prefab = candidate;
                        break;
                    }
                }
            }
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = prefab.name;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++) mats[i] = Convert(mats[i], mode);
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            if (go.GetComponentsInChildren<Renderer>(true).Length == 0)
            {
                Object.Destroy(go);
                return null;
            }
            return go;
        }

        /// <summary>
        /// The importer stores Kd (alpha = d) in _Color, Ns / 250 in _Glossiness and Ks in _Metallic.
        /// Opaque parts get the portal material, d &lt; 1 the glass one; holo_* pedestal parts glow.
        /// </summary>
        Material Convert(Material src, int mode)
        {
            if (src == null) return portal;
            var key = (src, mode);
            if (converted.TryGetValue(key, out var m)) return m;
            var c = src.HasProperty("_Color") ? src.color : Color.white;
            if (src.HasProperty("_BaseColor")) c = src.GetColor("_BaseColor");
            var see = c.a < 0.999f;
            var template = mode == 2 ? hologram : see ? glass : portal;
            m = new Material(template) { name = src.name + (mode == 2 ? " (holo)" : "") };
            m.SetColor("_Color", c);
            m.SetFloat("_Gloss", src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : 0.16f);
            m.SetFloat("_Spec", src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0.4f);
            m.SetFloat("_Emission", src.name.StartsWith("holo_") ? 1f : 0f);
            m.SetFloat("_Alpha", 1f);
            m.SetFloat("_HoloTint", mode == 2 ? 0.3f : 0f);
            var texture = src.mainTexture;
            if (texture == null && src.HasProperty("_BaseMap")) texture = src.GetTexture("_BaseMap");
            if (texture != null && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
            // Glass after its contents: transparent parts sort behind the dish's opaque ones in the same queue band.
            if (mode != 2 && see) m.renderQueue = 3000 + 10;
            converted[key] = m;
            return m;
        }

        /// <summary>World-space bounds of everything rendered under <paramref name="root"/>.</summary>
        public static Bounds BoundsOf(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
