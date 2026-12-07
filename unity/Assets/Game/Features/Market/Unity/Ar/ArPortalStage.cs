using Game.Market.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Market.Unity
{
    /// <summary>
    /// The AR Portal's little 3D set, far from the street on its own layer: a dark table disc, the holo pedestal, the dish,
    /// soft bokeh lights and a perspective camera that orbits them into a RenderTexture. It renders only while the portal is open.
    /// </summary>
    public sealed class ArPortalStage : MonoBehaviour
    {
        public const int Layer = 30;
        public const float YawDefault = 30f, PitchDefault = 30f;
        public const float PitchMin = 10f, PitchMax = 70f, ZoomMin = 0.7f, ZoomMax = 1.6f;
        const float Fov = 30f;
        /// <summary>Framing: the bounding sphere of pedestal + dish at this fraction of the frame (the hero target's framing).</summary>
        const float Fit = 0.86f;

        Camera cam;
        RenderTexture rt;
        Transform dishHolder, pedestal, bokeh;
        GameObject dishModel;
        SpriteRenderer fallback;
        DishModels models;
        Vector3 centre;
        float radius = 0.2f;

        public float Yaw = YawDefault, Pitch = PitchDefault, Zoom = 1f;
        public RenderTexture Texture => rt;
        public Camera Camera => cam;
        /// <summary>False when the current dish's model failed to load (the 2D art stands in).</summary>
        public bool ModelLoaded { get; private set; }

        public static ArPortalStage Create(DishModels models, MarketArt art)
        {
            var go = new GameObject("ArPortalStage");
            go.transform.position = new Vector3(0, -1000, 0);
            var s = go.AddComponent<ArPortalStage>();
            s.Build(models, art);
            return s;
        }

        void Build(DishModels m, MarketArt art)
        {
            models = m;
            gameObject.layer = Layer;
            // The street camera never sees the portal set.
            foreach (var c in Camera.allCameras) c.cullingMask &= ~(1 << Layer);

            var camGo = new GameObject("PortalCamera");
            camGo.transform.SetParent(transform, false);
            camGo.layer = Layer;
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 20f;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Navy;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.enabled = false;

            // Table disc and the cyan pool of light under the pedestal.
            var floor = new GameObject("Table", typeof(MeshFilter), typeof(MeshRenderer));
            floor.layer = Layer;
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3(0, -0.002f, 0);
            floor.GetComponent<MeshFilter>().sharedMesh = Disc(0.75f, 48);
            var floorMat = new Material(Resources.Load<Material>("Market/Materials/DishPortal"));
            floorMat.SetColor("_Color", new Color(0.045f, 0.065f, 0.13f));
            floorMat.SetFloat("_Spec", 0.15f);
            floorMat.SetFloat("_Gloss", 0.1f);
            floorMat.SetFloat("_Emission", 0.8f); // mostly flat: the table stays a dark disc instead of catching the rims
            var fr = floor.GetComponent<MeshRenderer>();
            fr.sharedMaterial = floorMat;
            fr.shadowCastingMode = ShadowCastingMode.Off;

            var pool = new GameObject("Pool");
            pool.layer = Layer;
            pool.transform.SetParent(transform, false);
            pool.transform.localPosition = new Vector3(0, 0.001f, 0);
            pool.transform.localEulerAngles = new Vector3(90, 0, 0);
            pool.transform.localScale = Vector3.one * 0.16f;
            var psr = pool.AddComponent<SpriteRenderer>();
            var soft = SoftDot();
            psr.sprite = soft;
            psr.sharedMaterial = art.Additive;
            psr.color = new Color(Palette.Cyan.r, Palette.Cyan.g, Palette.Cyan.b, 0.2f);
            pool.transform.localScale = Vector3.one * (0.62f / soft.bounds.size.x);

            var ped = models.SpawnPedestal(transform, Layer);
            if (ped != null) pedestal = ped.transform;

            dishHolder = new GameObject("Dish").transform;
            dishHolder.SetParent(transform, false);
            dishHolder.localPosition = new Vector3(0, 0.04f, 0);
            dishHolder.gameObject.layer = Layer;

            var fb = new GameObject("Fallback");
            fb.layer = Layer;
            fb.transform.SetParent(transform, false);
            fallback = fb.AddComponent<SpriteRenderer>();
            fallback.enabled = false;

            // Soft out-of-focus market lights behind the dish, carried with the camera.
            bokeh = new GameObject("Bokeh").transform;
            bokeh.SetParent(cam.transform, false);
            bokeh.gameObject.layer = Layer;
            Color[] tints = { Palette.Magenta, Palette.Cyan, Palette.Hex(0xffb347), Palette.Hex(0xa46bff), Palette.Hex(0xff4a3a) };
            var rng = new System.Random(11);
            for (var i = 0; i < 16; i++)
            {
                var b = new GameObject("Bokeh" + i);
                b.layer = Layer;
                b.transform.SetParent(bokeh, false);
                var depth = 5f + (float)rng.NextDouble() * 3f;
                var half = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * depth;
                var x = ((float)rng.NextDouble() * 2f - 1f) * half * 1.8f;
                var y = (0.05f + (float)rng.NextDouble() * 0.95f) * half;
                b.transform.localPosition = new Vector3(x, y, depth);
                b.transform.localScale = Vector3.one * ((0.05f + (float)rng.NextDouble() * 0.06f) * depth / soft.bounds.size.x);
                var sr = b.AddComponent<SpriteRenderer>();
                sr.sprite = soft;
                sr.sharedMaterial = art.Additive;
                var t = tints[rng.Next(tints.Length)];
                sr.color = new Color(t.r, t.g, t.b, 0.16f + (float)rng.NextDouble() * 0.14f);
            }
        }

        /// <summary>Shows the dish on the pedestal; false when its model could not load (the dish art ×4 stands in).</summary>
        public bool SetDish(DishRecord dish, Sprite art2d)
        {
            if (dishModel != null)
            {
                if (Application.isPlaying) Destroy(dishModel);
                else DestroyImmediate(dishModel);
            }
            dishModel = models.Spawn(dish, dishHolder, Layer);
            ModelLoaded = dishModel != null;
            if (ModelLoaded)
            {
                // Imported GLBs do not all preserve the same root pivot or unit
                // scale. Normalize from the actual imported renderer bounds so
                // the dish is visible and sits on the portal pedestal in every
                // Unity/glTFast import configuration.
                var imported = DishModels.BoundsOf(dishModel);
                var importedHeight = Mathf.Max(0.0001f, imported.size.y);
                var desiredHeight = dish.Id == "r1-1" || dish.Id == "r3-1"
                    ? 0.27f
                    : importedHeight * models.PortalScale(dish);
                dishModel.transform.localScale = Vector3.one * (desiredHeight / importedHeight);
                imported = DishModels.BoundsOf(dishModel);
                dishModel.transform.localPosition += new Vector3(0f, 0.04f - imported.min.y, 0f);
                fallback.enabled = false;
            }
            else
            {
                Debug.LogWarning($"AR Portal: no Unity-imported 3D model found for '{dish.Id}' ({dish.Xr}). Add the matching prefab under Resources/Market/models/dishes; showing 2D fallback.");
                fallback.sprite = art2d;
                fallback.enabled = art2d != null;
                // 48 px art at 16 PPU is 3 units; ×4 on the 0.3 m pedestal reads at about 0.2 m.
                // About ×4 on screen, standing just above the pedestal so its holo rim shows below the art.
                fallback.transform.localScale = Vector3.one * (0.2f / 3f);
                fallback.transform.localPosition = new Vector3(0, 0.04f + 0.11f, 0);
            }
            Frame();
            return ModelLoaded;
        }

        void Frame()
        {
            var b = new Bounds(transform.position + new Vector3(0, 0.02f, 0), new Vector3(0.3f, 0.042f, 0.3f));
            if (dishModel != null) b.Encapsulate(DishModels.BoundsOf(dishModel));
            else b.Encapsulate(new Bounds(transform.position + new Vector3(0, 0.15f, 0), new Vector3(0.2f, 0.2f, 0.02f)));
            centre = b.center;
            radius = b.extents.magnitude;
        }

        /// <summary>Turns rendering on or off and keeps the RenderTexture at the view's pixel size (max 1600 × 1000).</summary>
        public void SetRendering(bool on, Vector2 viewPixels)
        {
            if (on)
            {
                var w = Mathf.Max(64, viewPixels.x);
                var h = Mathf.Max(64, viewPixels.y);
                var k = Mathf.Min(1f, Mathf.Min(1600f / w, 1000f / h));
                var iw = Mathf.RoundToInt(w * k);
                var ih = Mathf.RoundToInt(h * k);
                if (rt == null || rt.width != iw || rt.height != ih)
                {
                    if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
                    rt = new RenderTexture(iw, ih, 24, RenderTextureFormat.ARGB32) { name = "ArPortalView", antiAliasing = 2 };
                    rt.Create();
                    cam.targetTexture = rt;
                }
            }
            cam.enabled = on;
        }

        void LateUpdate()
        {
            if (cam.enabled) Apply();
        }

        /// <summary>Places the camera from yaw, pitch and zoom around the framed set.</summary>
        public void Apply()
        {
            if (fallback.enabled) fallback.transform.rotation = cam.transform.rotation;
            var aspect = rt != null ? (float)rt.width / rt.height : 1.6f;
            cam.aspect = aspect;
            var half = Fov * 0.5f * Mathf.Deg2Rad;
            // Fit vertically, or horizontally when the view is taller than wide.
            var fitHalf = aspect >= 1f ? half : Mathf.Atan(Mathf.Tan(half) * aspect);
            var dist = radius / Mathf.Sin(fitHalf) * Fit * Zoom;
            var yaw = Yaw * Mathf.Deg2Rad;
            var pitch = Pitch * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));
            cam.transform.position = centre + dir * dist;
            cam.transform.LookAt(centre);
        }

        void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
        }

        static Sprite softDot;

        /// <summary>A smooth round light (the pixel glow sprites are dithered, which reads as a checker in 3D).</summary>
        static Sprite SoftDot()
        {
            if (softDot != null) return softDot;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "SoftDot" };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var dx = (x + 0.5f) / n * 2f - 1f;
                    var dy = (y + 0.5f) / n * 2f - 1f;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    var a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1f, d));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            softDot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 64f);
            return softDot;
        }

        static Mesh Disc(float r, int segments)
        {
            var v = new Vector3[segments + 1];
            var n = new Vector3[segments + 1];
            var t = new int[segments * 3];
            v[0] = Vector3.zero;
            n[0] = Vector3.up;
            for (var i = 0; i < segments; i++)
            {
                var a = i * Mathf.PI * 2f / segments;
                v[i + 1] = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                n[i + 1] = Vector3.up;
                t[i * 3] = 0;
                t[i * 3 + 1] = (i + 1) % segments + 1;
                t[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "TableDisc", vertices = v, normals = n, triangles = t };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
