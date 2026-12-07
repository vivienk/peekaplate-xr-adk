using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>A shop's local geometry and live elements. Origin is the centre of its street threshold; up is −Z.</summary>
    internal sealed class StorefrontModel
    {
        public readonly LowPoly Geometry;
        public readonly int Depth;
        public readonly Vector3 Chef, Sign;
        public readonly Vector3[] Steam;
        public Vector3 Flame;
        public Vector3[] Lamps;

        public StorefrontModel(LowPoly geometry, int depth, Vector3 chef, Vector3 sign, params Vector3[] steam)
        {
            Geometry = geometry;
            Depth = depth;
            Chef = chef;
            Sign = sign;
            Steam = steam;
        }
    }

    /// <summary>A shop's rendered volume, which can get out of the way when the orbit passes immediately behind it.</summary>
    internal sealed class StorefrontView
    {
        static readonly int CameraFade = Shader.PropertyToID("_CameraFade");
        readonly Renderer[] renderers;
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        public readonly Bounds Bounds;
        public float Opacity { get; private set; } = 1f;
        public bool Clearing { get; set; }

        public StorefrontView(Transform root, Bounds bounds)
        {
            Bounds = bounds;
            renderers = root.GetComponentsInChildren<Renderer>(true);
        }

        public void FadeTo(float target, float t)
        {
            var next = Mathf.Lerp(Opacity, target, t);
            if (Mathf.Abs(next - target) < 0.004f) next = target;
            if (next == Opacity) return;
            Opacity = next;
            foreach (var renderer in renderers)
            {
                renderer.forceRenderingOff = Opacity == 0f;
                renderer.GetPropertyBlock(properties);
                properties.SetFloat(CameraFade, Opacity);
                renderer.SetPropertyBlock(properties);
            }
        }
    }

    internal static partial class StorefrontModels
    {
        public static StorefrontModel For(string kind)
        {
            switch (kind)
            {
                case "ramen": return Ramen();
                case "cafe": return Cafe();
                case "thai": return Thai();
                case "pearl": return Pearl();
                case "ember": return Ember();
                case "tide": return Tide();
                case "kaigan": return Kaigan();
                default: return null;
            }
        }
    }
}
