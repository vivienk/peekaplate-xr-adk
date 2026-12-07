using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>Sorting bands (all on the default layer). Y-sorted world objects share order 0.</summary>
    public static class Order
    {
        public const int Ground = -1000, Decal = -900, Reflection = -800, PlayerReflection = -790, Charm = -780;
        public const int World = 0, Glow = 500, Fx = 550, Overhead = 600, OverheadGlow = 610, Rain = 700;
    }

    /// <summary>Something the player can focus and use.</summary>
    public sealed class Interactable
    {
        public string Id;
        public InteractKind Kind;
        public string Name;
        public string Verb;
        public string Dye = "cream";
        public Rect Zone;
        public bool Ellipse;
        /// <summary>World point the name label sits above.</summary>
        public Vector2 PromptAnchor;
        /// <summary>World rect of the visible sprite, for click-to-interact.</summary>
        public Rect Hit;
        public Bounds? ModelHit;
        public SpriteRenderer HitSprite;
        internal StorefrontView Storefront;
        /// <summary>The street row the thing stands on: its canvas points (anchor, hit) lift from here into 3D.</summary>
        public float Base = float.NaN;

        /// <summary>The 3D point the name label hangs above.</summary>
        public Vector3 LabelPoint => float.IsNaN(Base) ? (Vector3)PromptAnchor : WorldLook.Lift(PromptAnchor, Base);

        /// <summary>Distance to a model, upright sprite, or flat street object under the cursor.</summary>
        public bool TryHitBy(Ray ray, out float distance)
        {
            if (ModelHit is Bounds model)
            {
                if ((Storefront == null || Storefront.Opacity >= 0.5f) && model.IntersectRay(ray, out distance)) return true;
                distance = float.PositiveInfinity;
                return false;
            }
            if (HitSprite != null && HitSprite.sprite != null)
            {
                var plane = new Plane(HitSprite.transform.forward, HitSprite.transform.position);
                if (plane.Raycast(ray, out distance))
                {
                    var local = HitSprite.transform.InverseTransformPoint(ray.GetPoint(distance));
                    local.z = 0f;
                    if (HitSprite.sprite.bounds.Contains(local)) return true;
                }
                distance = float.PositiveInfinity;
                return false;
            }
            var flat = Ellipse || float.IsNaN(Base);
            var axis = flat ? ray.direction.z : ray.direction.y;
            distance = float.PositiveInfinity;
            if (Mathf.Abs(axis) < 1e-4f) return false;
            var t = (flat ? -ray.origin.z : Base - ray.origin.y) / axis;
            if (t < 0f) return false;
            var p = ray.GetPoint(t);
            if (!Hit.Contains(flat ? (Vector2)p : new Vector2(p.x, Base - p.z))) return false;
            distance = t;
            return true;
        }
        public System.Func<bool> Available = () => true;
        public object Data;
    }

    /// <summary>An additive glow that can dim with a flickering sign and gently shimmer.</summary>
    public sealed class Glow : MonoBehaviour
    {
        SpriteRenderer sr;
        Color baseColor;
        SpriteAnim link;
        float dimAlpha;
        MarketClock clock;
        Vector3 basePos;
        float shimmerT;
        bool shimmer;

        public static Glow Create(Transform parent, MarketArt art, MarketClock clock, Vector3 pos, Color tint, float alpha, float scale,
            int order = Order.Glow, SpriteAnim flickerLink = null, string sprite = "world/fx/glow-radial", float pivotY = 0.5f, bool shimmer = false)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            // Halos stand where their lamp hangs; reflections and puddle shine lie on the wet street.
            var stand = WorldLook.Standing(order);
            go.transform.position = stand ? pos : new Vector3(pos.x, pos.y, -0.02f);
            go.transform.rotation = stand ? WorldLook.Billboard : Quaternion.identity;
            if (!stand) go.layer = WorldLook.FlatLayer;
            go.transform.localScale = new Vector3(scale, scale, 1);
            var g = go.AddComponent<Glow>();
            g.sr = go.AddComponent<SpriteRenderer>();
            g.sr.sprite = stand && sprite == "world/fx/glow-radial" && Mathf.Approximately(pivotY, 0.5f)
                ? WorldLook.LampHalo : art.Single(sprite, 0.5f, pivotY);
            g.sr.sharedMaterial = WorldLook.Glow != null ? WorldLook.Glow : art.Additive;
            g.sr.sortingOrder = order;
            g.baseColor = new Color(tint.r, tint.g, tint.b, alpha);
            g.sr.color = g.baseColor;
            g.link = flickerLink;
            g.dimAlpha = alpha * 0.66f;
            g.clock = clock;
            g.basePos = go.transform.position;
            g.shimmer = shimmer;
            return g;
        }

        public void SetStretch(float sx, float sy) => transform.localScale = new Vector3(sx, sy, 1);

        void Update()
        {
            if (link != null)
            {
                var c = baseColor;
                if (link.IsDim) c.a = dimAlpha;
                sr.color = c;
            }
            if (shimmer && clock != null)
            {
                if (clock.ReducedMotion) { transform.position = basePos; return; }
                shimmerT += clock.Dt;
                if (shimmerT >= 0.25f)
                {
                    shimmerT = 0;
                    var dx = Random.Range(-1, 2) / 16f;
                    transform.position = basePos + new Vector3(dx, 0, 0);
                }
            }
        }
    }

    /// <summary>Gently bobs a sprite up and down (floating lanterns).</summary>
    public sealed class Bob : MonoBehaviour
    {
        public MarketClock Clock;
        public float Amplitude = 2f / 16f, Period = 3f, Phase;
        Vector3 basePos;
        float t;

        void Start() => basePos = transform.localPosition;

        void Update()
        {
            if (Clock == null) return;
            if (Clock.ReducedMotion) { transform.localPosition = basePos; return; }
            t += Clock.Dt;
            var y = Mathf.Round(Mathf.Sin((t / Period + Phase) * Mathf.PI * 2f) * Amplitude * 16f) / 16f;
            transform.localPosition = basePos + new Vector3(0, 0, -y);
        }
    }

    /// <summary>Puffs of tinted steam rising from a kitchen point: 3 per second, 1.6 s life, frames across the life, fading over the last 40 %.</summary>
    public sealed class SteamEmitter : MonoBehaviour
    {
        sealed class Puff
        {
            public SpriteRenderer Sr;
            public float Age;
            public float Drift;
            public Vector3 Start;
        }

        MarketClock clock;
        CameraRig camera;
        Sprite[] frames;
        Color[] tints;
        readonly List<Puff> puffs = new List<Puff>();
        float timer;
        int tintIndex;
        public float Rate = 3f;
        /// <summary>Rise speed in px/s and the puff's alpha before it fades (Ember's smoke rises faster and greyer).</summary>
        public float Rise = 10f;
        public float MaxAlpha = 0.85f;

        public static SteamEmitter Create(Transform parent, MarketArt art, MarketClock clock, Vector3 pos, params Color[] tints)
        {
            var go = new GameObject("Steam");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = WorldLook.Billboard;
            var e = go.AddComponent<SteamEmitter>();
            e.camera = FindAnyObjectByType<CameraRig>();
            e.clock = clock;
            e.frames = art.Frames("world/fx/steam-puff", 16, 16, 0.5f, 0f);
            e.tints = tints;
            for (var i = 0; i < 8; i++)
            {
                var p = new GameObject("Puff");
                p.transform.SetParent(go.transform, false);
                var sr = p.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = WorldLook.Soft;
                sr.sortingOrder = Order.Fx - 10;
                sr.enabled = false;
                e.puffs.Add(new Puff { Sr = sr, Age = 99 });
            }
            e.timer = Random.value / e.Rate;
            return e;
        }

        void Update()
        {
            var dt = clock.Dt;
            if (dt <= 0) return;
            timer -= dt;
            if (timer <= 0)
            {
                timer += 1f / Rate;
                foreach (var p in puffs)
                {
                    if (p.Age < 1.6f) continue;
                    p.Age = 0;
                    p.Drift = Random.Range(-4f, 4f) / 16f;
                    p.Start = transform.position + new Vector3(Random.Range(-1, 2) / 16f, 0, 0);
                    var c = tints[tintIndex++ % tints.Length];
                    p.Sr.color = c;
                    p.Sr.enabled = true;
                    break;
                }
            }
            foreach (var p in puffs)
            {
                if (p.Age >= 1.6f) { p.Sr.enabled = false; continue; }
                p.Age += dt;
                var k = Mathf.Clamp01(p.Age / 1.6f);
                p.Sr.sprite = frames[Mathf.Min(3, (int)(k * 4))];
                if (camera != null) p.Sr.transform.rotation = camera.Billboard;
                var pos = p.Start + new Vector3(p.Drift * k, 0, -Rise / 16f * p.Age);
                p.Sr.transform.position = new Vector3(Mathf.Round(pos.x * 16f) / 16f, pos.y, Mathf.Round(pos.z * 16f) / 16f);
                var c = p.Sr.color;
                c.a = k < 0.6f ? MaxAlpha : Mathf.Lerp(MaxAlpha, 0f, (k - 0.6f) / 0.4f);
                p.Sr.color = c;
            }
        }
    }

    /// <summary>A one-shot sprite animation that removes itself (sparkles, ripples, splashes, hearts).</summary>
    public sealed class OneShot : MonoBehaviour
    {
        SpriteRenderer sr;
        Sprite[] frames;
        float frameTime, t, life, rise;
        bool fade, stand;
        Vector3 start;
        MarketClock clock;

        public static OneShot Play(Transform parent, MarketClock clock, Sprite[] frames, Vector3 pos, float frameTime, int order,
            float hold = 0f, float rise = 0f, bool fade = false, Color? tint = null, Material mat = null)
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(parent, false);
            var stand = WorldLook.Standing(order);
            if (!stand)
            {
                pos.z = -0.015f;
                go.layer = WorldLook.FlatLayer;
            }
            go.transform.position = pos;
            go.transform.rotation = stand ? WorldLook.Billboard : Quaternion.identity;
            var o = go.AddComponent<OneShot>();
            o.stand = stand;
            o.sr = go.AddComponent<SpriteRenderer>();
            o.sr.sortingOrder = order;
            o.sr.sharedMaterial = mat != null ? (mat.name.Contains("Additive") && WorldLook.Glow != null ? WorldLook.Glow : mat) : fade ? WorldLook.Soft : WorldLook.Lit;
            if (tint.HasValue) o.sr.color = tint.Value;
            o.frames = frames;
            o.frameTime = frameTime;
            o.life = Mathf.Max(frames.Length * frameTime, hold);
            o.rise = rise;
            o.fade = fade;
            o.start = pos;
            o.clock = clock;
            o.sr.sprite = frames[0];
            return o;
        }

        void Update()
        {
            t += clock != null ? clock.Dt : Time.deltaTime;
            if (t >= life) { Destroy(gameObject); return; }
            var i = Mathf.Min(frames.Length - 1, (int)(t / frameTime));
            sr.sprite = frames[i];
            var k = t / life;
            if (rise != 0 && (clock == null || !clock.ReducedMotion))
                transform.position = start + (stand ? new Vector3(0, 0, -Mathf.Round(rise * k * 16f) / 16f) : new Vector3(0, Mathf.Round(rise * k * 16f) / 16f, 0));
            if (fade)
            {
                var c = sr.color;
                c.a = 1f - k;
                sr.color = c;
            }
        }
    }
}

namespace Game.Market.Unity
{
    /// <summary>A lantern arch swaying ±1 px every 1.5 s (still with Reduced motion).</summary>
    public sealed class Sway : UnityEngine.MonoBehaviour
    {
        public MarketClock Clock;
        UnityEngine.Vector3 basePos;
        float t;

        void Start() => basePos = transform.position;

        void Update()
        {
            if (Clock == null) return;
            if (Clock.ReducedMotion) { transform.position = basePos; return; }
            t += Clock.Dt;
            var step = (int)(t / 1.5f) % 2 == 0 ? 1f : -1f;
            transform.position = basePos + new UnityEngine.Vector3(step / 16f, 0, 0);
        }
    }

    /// <summary>A fog band scrolling sideways at its drift speed, wrapping every tile period (still with Reduced motion).</summary>
    public sealed class FogDrift : UnityEngine.MonoBehaviour
    {
        public MarketClock Clock;
        public float Speed;
        public float Wrap = 8f;
        float offset;

        void Update()
        {
            if (Clock == null || Clock.ReducedMotion) return;
            offset = UnityEngine.Mathf.Repeat(offset + Speed * Clock.Dt, Wrap);
            var p = transform.position;
            transform.position = new UnityEngine.Vector3(UnityEngine.Mathf.Round((offset - Wrap) * 16f) / 16f, p.y, p.z);
        }
    }
}

namespace Game.Market.Unity
{
    /// <summary>Swaps the bay's two ground frames every 600 ms (frame A with Reduced motion).</summary>
    public sealed class WaterFrames : UnityEngine.MonoBehaviour
    {
        MarketClock clock;
        UnityEngine.SpriteRenderer sr;
        UnityEngine.Sprite a, b;
        float t;

        public void Init(MarketClock c, UnityEngine.SpriteRenderer r, UnityEngine.Sprite frameA, UnityEngine.Sprite frameB)
        {
            clock = c;
            sr = r;
            a = frameA;
            b = frameB;
        }

        void Update()
        {
            if (clock.ReducedMotion) { sr.sprite = a; return; }
            t += clock.Dt;
            sr.sprite = (int)(t / 0.6f) % 2 == 0 ? a : b;
        }
    }
}
