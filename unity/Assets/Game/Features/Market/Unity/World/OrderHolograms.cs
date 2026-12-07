using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// The served order over an Order Portal's table: the first three dishes as small turning 3D holograms with a cyan glow,
    /// drawn by the 2D street camera. Destroying the object clears them.
    /// </summary>
    public sealed class OrderHolograms : MonoBehaviour
    {
        const float Width = 1.5f;        // tiles per hologram, big enough to read over the portal table
        const float Spacing = 1.7f;       // apart, side by side
        const float Tilt = 0f;            // the 3D camera already looks down on the dishes
        const float TurnSpeed = 30f;
        const float FadeTime = 0.5f, MaxAlpha = 0.9f;

        readonly List<Transform> spinners = new List<Transform>();
        readonly List<Transform> cards = new List<Transform>();
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Glow> glows = new List<Glow>();
        MaterialPropertyBlock block;
        MarketClock clock;
        float age, bob;

        public static OrderHolograms Create(Transform parent, Vector3 anchorWorld, IReadOnlyList<DishRecord> dishes, DishModels models, MarketClock clock, MarketArt art)
        {
            var go = new GameObject("OrderHolograms");
            go.transform.SetParent(parent, false);
            go.transform.position = anchorWorld;
            go.transform.rotation = WorldLook.Stand;
            var h = go.AddComponent<OrderHolograms>();
            h.clock = clock;
            h.block = new MaterialPropertyBlock();
            var n = Mathf.Min(3, dishes.Count);
            for (var i = 0; i < n; i++)
            {
                var x = (i - (n - 1) * 0.5f) * Spacing;
                var slot = new GameObject("Slot" + i).transform;
                slot.SetParent(go.transform, false);
                slot.localPosition = new Vector3(x, 0.35f, -0.5f); // floating over the table, under the lantern string
                slot.localEulerAngles = new Vector3(Tilt, 0, 0);
                var spinner = new GameObject("Spin").transform;
                spinner.SetParent(slot, false);
                spinner.localEulerAngles = new Vector3(0, i * 40f, 0);
                var model = models.SpawnHologram(dishes[i], spinner, go.layer);
                if (model != null)
                {
                    // Scale to fit the slot width, standing on the slot point.
                    model.transform.localPosition = Vector3.zero;
                    var b = DishModels.BoundsOf(model);
                    var span = Mathf.Max(b.size.x, b.size.z, b.size.y * 0.8f, 0.01f);
                    model.transform.localScale = Vector3.one * (Width / span);
                    foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sortingOrder = Order.Fx;
                        h.renderers.Add(r);
                    }
                    h.spinners.Add(spinner);
                }
                else
                {
                    // No model: the dish art as a flat hologram card.
                    var sr = new GameObject("Card").AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(spinner, false);
                    sr.sprite = art.PackageImage(dishes[i].Image);
                    sr.sharedMaterial = WorldLook.Player;
                    sr.sortingOrder = Order.Fx;
                    var span = sr.sprite != null ? Mathf.Max(0.01f, sr.sprite.bounds.size.x) : 3f;
                    sr.transform.localScale = Vector3.one * (Width / span);
                    sr.transform.localPosition = new Vector3(0, 0, 0);
                    h.renderers.Add(sr);
                    // A flat card never turns edge-on: it faces the street camera and bobs instead.
                    h.cards.Add(spinner);
                }
                var glow = Glow.Create(go.transform, art, clock, slot.position + new Vector3(0, 0, 0.3f), Palette.Cyan, 0.28f, 0.5f, Order.Glow);
                h.glows.Add(glow);
            }
            h.Apply(0f);
            return h;
        }

        void Update()
        {
            var dt = clock != null ? clock.Dt : Time.deltaTime;
            if (age < FadeTime)
            {
                age += clock != null && clock.Paused ? 0f : Time.unscaledDeltaTime;
                Apply(Mathf.Clamp01(age / FadeTime));
            }
            foreach (var s in spinners) s.Rotate(0, TurnSpeed * dt, 0, Space.Self);
            bob += dt;
            for (var i = 0; i < cards.Count; i++)
            {
                cards[i].rotation = WorldLook.Billboard;
                cards[i].localPosition = new Vector3(0, 0.06f * Mathf.Sin(bob * 2f + i * 1.3f), 0);
            }
        }

        void Apply(float k)
        {
            var a = MaxAlpha * k;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (r is SpriteRenderer sr)
                {
                    sr.color = new Color(0.75f, 1f, 1f, a);
                    continue;
                }
                r.GetPropertyBlock(block);
                block.SetFloat("_Alpha", a);
                r.SetPropertyBlock(block);
            }
            foreach (var g in glows)
                if (g != null) g.GetComponent<SpriteRenderer>().color = new Color(Palette.Cyan.r, Palette.Cyan.g, Palette.Cyan.b, 0.28f * k);
        }
    }
}
