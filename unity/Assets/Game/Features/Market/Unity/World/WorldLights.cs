using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// A district's point lights (lanterns, neon, windows, kitchen fires) and its night air. While the district is shown it
    /// hands the nearest lights, its ambient and its fog to the 3D look's shaders every frame.
    /// </summary>
    public sealed class WorldLights : MonoBehaviour
    {
        const int Max = 64;

        sealed class PointLight
        {
            public Vector3 Pos;
            public Color Color;
            public float Range, Intensity;
            public SpriteAnim Link;
            public Transform Follow;
            public Vector3 Offset;
        }

        readonly List<PointLight> lights = new List<PointLight>();
        readonly Vector4[] pos = new Vector4[Max];
        readonly Vector4[] col = new Vector4[Max];
        readonly List<(float d, PointLight l)> pick = new List<(float, PointLight)>();
        MarketClock clock;
        Color ambient, fog;
        Vector2 fogRange;
        float sky;

        static readonly int LightPos = Shader.PropertyToID("_MkLightPos");
        static readonly int LightCol = Shader.PropertyToID("_MkLightCol");
        static readonly int LightCount = Shader.PropertyToID("_MkLightCount");
        static readonly int Ambient = Shader.PropertyToID("_MkAmbient");
        static readonly int FogColor = Shader.PropertyToID("_MkFogColor");
        static readonly int FogParams = Shader.PropertyToID("_MkFog");

        /// <summary>How many of the nearest lights the shaders get (fewer in VR, where every pixel is drawn twice).</summary>
        public static int Limit = Max;

        /// <summary>Where the camera looks; the lights nearest it are the ones handed to the shaders.</summary>
        public static Vector3 Focus;

        /// <summary>The night sky behind the city: the district's fog colour, deepened, so low views end in navy and violet rather than black.</summary>
        public static Color Sky = Palette.Hex(0x070614);

        public void Init(MarketClock c, string district)
        {
            clock = c;
            switch (district)
            {
                case MarketDistricts.LanternSteps:
                    ambient = new Color(0.50f, 0.40f, 0.56f);
                    fog = new Color(0.16f, 0.08f, 0.22f, 0.75f);
                    fogRange = new Vector2(24f, 46f);
                    sky = 0.25f;
                    break;
                case MarketDistricts.FoglinePier:
                    ambient = new Color(0.38f, 0.42f, 0.6f);
                    fog = new Color(0.06f, 0.08f, 0.19f, 0.7f);
                    fogRange = new Vector2(23f, 46f);
                    sky = 0.3f;
                    break;
                default:
                    ambient = new Color(0.44f, 0.40f, 0.62f);
                    fog = new Color(0.10f, 0.07f, 0.24f, 0.8f);
                    fogRange = new Vector2(22f, 44f);
                    sky = 0.25f;
                    break;
            }
        }

        public void Add(Vector3 at, Color c, float range, float intensity, SpriteAnim link = null, Transform follow = null)
        {
            lights.Add(new PointLight
            {
                Pos = at, Color = c, Range = range, Intensity = intensity, Link = link, Follow = follow,
                Offset = follow != null ? at - follow.position : Vector3.zero,
            });
        }

        void LateUpdate()
        {
            pick.Clear();
            foreach (var l in lights)
            {
                if (l.Follow != null) l.Pos = l.Follow.position + l.Offset;
                var d = (l.Pos - Focus).sqrMagnitude;
                pick.Add((d, l));
            }
            var limit = Mathf.Clamp(Limit, 1, Max);
            if (pick.Count > limit) pick.Sort((a, b) => a.d.CompareTo(b.d));
            var n = Mathf.Min(limit, pick.Count);
            var t = Time.unscaledTime;
            for (var i = 0; i < n; i++)
            {
                var l = pick[i].l;
                var k = l.Intensity;
                if (l.Link != null && l.Link.IsDim) k *= 0.6f;
                // A slow candle breath so the light is never quite still.
                if (clock == null || !clock.ReducedMotion) k *= 1f + 0.05f * Mathf.Sin(t * 2.1f + i * 1.7f);
                pos[i] = new Vector4(l.Pos.x, l.Pos.y, l.Pos.z, l.Range);
                col[i] = new Vector4(l.Color.r * k, l.Color.g * k, l.Color.b * k, 1);
            }
            Shader.SetGlobalVectorArray(LightPos, pos);
            Shader.SetGlobalVectorArray(LightCol, col);
            Shader.SetGlobalFloat(LightCount, n);
            Shader.SetGlobalVector(Ambient, new Vector4(ambient.r, ambient.g, ambient.b, sky));
            Shader.SetGlobalVector(FogColor, fog);
            Sky = new Color(fog.r * 0.72f, fog.g * 0.72f, fog.b * 0.72f, 1f);
            Shader.SetGlobalVector(FogParams, new Vector4(fogRange.x, fogRange.y, 0, 0));
        }
    }
}
