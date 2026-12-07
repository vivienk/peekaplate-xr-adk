using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Market.Unity
{
    /// <summary>
    /// The city's rooftop clutter and street wiring as chunky low-poly pieces: air-con units, water tanks, vents,
    /// antennas with warning lights, stair huts, holo billboards facing the street, and cables strung with lanterns
    /// over the lanes. Placed from the block heights with a fixed seed, so every visit shows the same skyline.
    /// </summary>
    public sealed partial class MarketWorld
    {
        static readonly Color Metal = new Color(0.22f, 0.23f, 0.34f);
        static readonly Color MetalDark = new Color(0.1f, 0.1f, 0.17f);
        static readonly Color Rust = new Color(0.33f, 0.29f, 0.4f);
        static readonly Color Cable = new Color(0.07f, 0.06f, 0.12f);

        /// <summary>Low-poly bodies behind the props' art (machines, crates, barrels, pots, plinths), built with the rooftops.</summary>
        readonly LowPoly bodies = new LowPoly();

        /// <summary>Gives a standing prop a solid body on its footprint: a box, or an n-sided drum when <paramref name="sides"/> &gt; 0.</summary>
        void Body(Rect footprint, float height, Color col, int sides = 0, float bottom = 0f)
        {
            if (sides > 0)
                bodies.Prism(footprint.center, Mathf.Min(footprint.width, footprint.height * 1.6f) * 0.5f, bottom, bottom + height, sides, col);
            else
                bodies.Box(new Vector3(footprint.x, footprint.y, bottom), new Vector3(footprint.width, footprint.height, height), col);
        }

        void BuildRoofs()
        {
            var lp = new LowPoly();
            var lanternColors = new[] { LanternRed, Amber, NeonMagenta, NeonCyan, Pink };
            for (var gx = 1; gx < gridW - 1; gx++)
                for (var gy = 1; gy < gridH - 1; gy++)
                {
                    var h = heights[gx, gy];
                    if (h <= 0) continue;
                    var cx = gx - Apron;
                    var cy = gy - Apron;
                    var edge = heights[gx, gy - 1] < h;
                    var flat = heights[gx + 1, gy] == h && heights[gx, gy + 1] == h && heights[gx + 1, gy + 1] == h && !edge;
                    var roll = Hash(gx, gy, 41) % 1000;

                    // Holo billboards stand on the street edge of roofs, one every so often.
                    if (edge && heights[gx + 1, gy] == h && heights[gx + 2 < gridW ? gx + 2 : gx, gy] == h && heights[gx, gy - 1] <= 0f
                        && Hash(gx / 9, gy, 5) % 3 == 0 && gx % 9 == 4)
                    {
                        Billboard(lp, new Vector2(cx + 1.5f, cy + 0.45f), h, Hash(gx, gy, 9));
                        continue;
                    }
                    if (edge) continue;
                    // Tall pieces only stand deep in a block, never on a roof just south of a street, where they would hide it.
                    var open = 0;
                    while (open < 6 && gy + open + 1 < gridH && heights[gx, gy + open + 1] > 0) open++;
                    var deep = open >= 5;
                    if (!deep)
                    {
                        if (roll < 90) AirCon(lp, new Vector3(cx + 0.15f, cy + 0.2f, h), Hash(gx, gy, 2) % 2 == 0);
                        else if (roll < 130) Vent(lp, new Vector2(cx + 0.5f, cy + 0.5f), h);
                        continue;
                    }
                    if (flat && roll < 22) { WaterTank(lp, new Vector2(cx + 1f, cy + 1f), h); continue; }
                    if (roll < 120) { AirCon(lp, new Vector3(cx + 0.15f, cy + 0.2f, h), Hash(gx, gy, 2) % 2 == 0); continue; }
                    if (roll < 165) { Vent(lp, new Vector2(cx + 0.5f, cy + 0.5f), h); continue; }
                    if (roll < 178) { Antenna(lp, new Vector2(cx + 0.5f, cy + 0.5f), h); continue; }
                    if (flat && roll < 200) StairHut(lp, new Vector3(cx + 0.2f, cy + 0.3f, h));
                }

            // Cables strung east–west over the north–south lanes (seen across the view, never end-on).
            for (var gy = 2; gy < gridH - 2; gy += 1)
                for (var gx = 1; gx < gridW - 2; gx++)
                {
                    if (heights[gx, gy] <= 0 || heights[gx + 1, gy] > 0) continue;
                    var gap = 1;
                    while (gx + gap < gridW && heights[gx + gap, gy] <= 0 && gap < 12) gap++;
                    if (gx + gap >= gridW || heights[gx + gap, gy] <= 0 || gap < 2 || gap > 10) continue;
                    if (Hash(gx, gy, 77) % 5 != 0) continue;
                    var hz = Mathf.Min(heights[gx, gy], heights[gx + gap, gy]) - 0.25f;
                    var a = new Vector3(gx - Apron + 1f, gy - Apron + 0.5f, -hz);
                    var b = new Vector3(gx - Apron + gap, gy - Apron + 0.5f, -hz);
                    StringCable(lp, a, b, lanternColors, Hash(gx, gy, 3));
                }
            AddMesh("Rooftops", lp, WorldLook.Props);
            AddMesh("PropBodies", bodies, WorldLook.Bodies);
        }

        void AddMesh(string name, LowPoly lp, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = lp.Build(name + " " + layout.District);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static void AirCon(LowPoly lp, Vector3 at, bool turned)
        {
            var size = turned ? new Vector3(0.6f, 0.75f, 0.5f) : new Vector3(0.75f, 0.55f, 0.5f);
            lp.Box(new Vector3(at.x, at.y, at.z), new Vector3(size.x, size.y, 0.08f), MetalDark);
            lp.Box(new Vector3(at.x + 0.03f, at.y + 0.03f, at.z + 0.08f), new Vector3(size.x - 0.06f, size.y - 0.06f, size.z), Metal, MetalDark);
            var c = new Vector2(at.x + size.x * 0.5f, at.y + size.y * 0.5f);
            lp.Prism(c, Mathf.Min(size.x, size.y) * 0.34f, at.z + 0.08f + size.z, at.z + 0.12f + size.z, 8, MetalDark);
            lp.Box(new Vector3(c.x - 0.03f, c.y - 0.2f, at.z + 0.12f + size.z), new Vector3(0.06f, 0.4f, 0.03f), Metal);
        }

        static void WaterTank(LowPoly lp, Vector2 c, float h)
        {
            for (var i = 0; i < 4; i++)
            {
                var o = new Vector2(i % 2 == 0 ? -0.45f : 0.45f, i < 2 ? -0.45f : 0.45f);
                lp.Box(new Vector3(c.x + o.x - 0.05f, c.y + o.y - 0.05f, h), new Vector3(0.1f, 0.1f, 0.7f), MetalDark);
            }
            lp.Box(new Vector3(c.x - 0.6f, c.y - 0.6f, h + 0.7f), new Vector3(1.2f, 1.2f, 0.08f), MetalDark);
            lp.Prism(c, 0.62f, h + 0.78f, h + 1.9f, 8, Rust);
            // Steel hoops and a ladder on the barrel, so it reads as a tank and not a dome.
            lp.Prism(c, 0.66f, h + 1.0f, h + 1.08f, 8, MetalDark, false);
            lp.Prism(c, 0.66f, h + 1.5f, h + 1.58f, 8, MetalDark, false);
            lp.Bar(new Vector3(c.x - 0.18f, c.y - 0.64f, -(h + 0.7f)), new Vector3(c.x - 0.18f, c.y - 0.64f, -(h + 1.95f)), 0.04f, Metal);
            lp.Bar(new Vector3(c.x + 0.18f, c.y - 0.64f, -(h + 0.7f)), new Vector3(c.x + 0.18f, c.y - 0.64f, -(h + 1.95f)), 0.04f, Metal);
            for (var r = 0.85f; r < 1.9f; r += 0.22f)
                lp.Bar(new Vector3(c.x - 0.18f, c.y - 0.64f, -(h + r)), new Vector3(c.x + 0.18f, c.y - 0.64f, -(h + r)), 0.03f, Metal);
            lp.Cone(c, 0.66f, h + 1.9f, h + 2.35f, 8, Rust * 0.9f + new Color(0, 0, 0, 0.1f));
        }

        static void Vent(LowPoly lp, Vector2 c, float h)
        {
            lp.Prism(c, 0.16f, h, h + 0.55f, 6, Metal);
            lp.Prism(c, 0.26f, h + 0.55f, h + 0.65f, 6, MetalDark);
            lp.Cone(c, 0.26f, h + 0.65f, h + 0.8f, 6, Metal);
        }

        void Antenna(LowPoly lp, Vector2 c, float h)
        {
            lp.Box(new Vector3(c.x - 0.2f, c.y - 0.2f, h), new Vector3(0.4f, 0.4f, 0.12f), MetalDark);
            lp.Bar(new Vector3(c.x, c.y, -h), new Vector3(c.x, c.y, -(h + 2.6f)), 0.08f, Metal);
            lp.Bar(new Vector3(c.x - 0.45f, c.y, -(h + 1.8f)), new Vector3(c.x + 0.45f, c.y, -(h + 1.8f)), 0.05f, Metal);
            lp.Bar(new Vector3(c.x - 0.3f, c.y, -(h + 2.2f)), new Vector3(c.x + 0.3f, c.y, -(h + 2.2f)), 0.05f, Metal);
            lp.Box(new Vector3(c.x - 0.08f, c.y - 0.08f, h + 2.6f), new Vector3(0.16f, 0.16f, 0.16f), new Color(1f, 0.16f, 0.22f));
        }

        static void StairHut(LowPoly lp, Vector3 at)
        {
            lp.Box(at, new Vector3(1.2f, 1.1f, 1.15f), new Color(0.17f, 0.15f, 0.25f));
            lp.Box(new Vector3(at.x + 0.4f, at.y - 0.02f, at.z), new Vector3(0.42f, 0.05f, 0.85f), MetalDark);
            lp.Box(new Vector3(at.x - 0.08f, at.y - 0.1f, at.z + 1.15f), new Vector3(1.36f, 1.3f, 0.1f), MetalDark);
            lp.Box(new Vector3(at.x + 0.52f, at.y - 0.06f, at.z + 0.9f), new Vector3(0.18f, 0.05f, 0.1f), new Color(1f, 0.8f, 0.4f));
        }

        void Billboard(LowPoly lp, Vector2 c, float h, int seed)
        {
            // A lattice stand holding a holo-ad panel up over the street.
            const float w = 2.4f, top = 2.8f, bottom = 0.7f;
            lp.Bar(new Vector3(c.x - w * 0.4f, c.y + 0.1f, -h), new Vector3(c.x - w * 0.4f, c.y + 0.1f, -(h + top)), 0.1f, MetalDark);
            lp.Bar(new Vector3(c.x + w * 0.4f, c.y + 0.1f, -h), new Vector3(c.x + w * 0.4f, c.y + 0.1f, -(h + top)), 0.1f, MetalDark);
            lp.Bar(new Vector3(c.x - w * 0.4f, c.y + 0.1f, -(h + bottom)), new Vector3(c.x + w * 0.4f, c.y + 0.1f, -(h + top - 0.2f)), 0.05f, MetalDark);
            lp.Box(new Vector3(c.x - w * 0.5f, c.y + 0.12f, h + bottom), new Vector3(w, 0.12f, top - bottom), MetalDark);
            string[] ads = { "holo-ad-1", "holo-ad-2", "holo-ad-3", "holo-ad-4", "holo-ad-5" };
            Color[] tints = { NeonViolet, NeonCyan, NeonMagenta, Palette.Hex(0x3ddc97), Amber };
            var k = seed % ads.Length;
            var frames = art.Frames("world/props/" + ads[k], 32, 48);
            for (var side = -1; side <= 1; side += 2)
            {
                var go = new GameObject("RoofAd");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(c.x + side * 0.6f, c.y + 0.05f, -(h + bottom + 0.05f));
                go.transform.rotation = WorldLook.Stand;
                go.transform.localScale = new Vector3(0.68f, (top - bottom - 0.1f) / 3f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = frames[0];
                sr.sharedMaterial = WorldLook.RoofCards;
                go.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.12f + side * 0.02f).Flicker(new Vector2(2f, 5f), 0.08f);
            }
            Lights.Add(new Vector3(c.x, c.y - 1.2f, -(h + 1.6f)), tints[k], 6.5f, 1.1f);
        }

        void StringCable(LowPoly lp, Vector3 a, Vector3 b, Color[] colors, int seed)
        {
            const int segs = 6;
            var sag = 0.25f + (b - a).magnitude * 0.06f;
            var prev = a;
            for (var i = 1; i <= segs; i++)
            {
                var t = i / (float)segs;
                var p = Vector3.Lerp(a, b, t) + new Vector3(0, 0, sag * 4f * t * (1 - t));
                lp.Bar(prev, p, 0.05f, Cable);
                if (i < segs && (seed + i) % 2 == 0)
                {
                    // A paper lantern on a short drop.
                    var col = colors[(seed + i) % colors.Length];
                    lp.Bar(p, p + new Vector3(0, 0, 0.18f), 0.02f, Cable);
                    var c2 = new Vector2(p.x, p.y);
                    var z = -p.z;
                    // Round paper: a barrel of three bands with dark ribs and caps, so it reads as a lantern up close too.
                    lp.Prism(c2, 0.075f, z - 0.21f, z - 0.18f, 10, MetalDark);
                    lp.Prism(c2, 0.11f, z - 0.27f, z - 0.21f, 10, col, false);
                    lp.Prism(c2, 0.14f, z - 0.42f, z - 0.27f, 10, col, false);
                    lp.Prism(c2, 0.11f, z - 0.48f, z - 0.42f, 10, col, false);
                    lp.Prism(c2, 0.145f, z - 0.35f, z - 0.34f, 10, Color.Lerp(col, MetalDark, 0.6f), false);
                    lp.Prism(c2, 0.125f, z - 0.43f, z - 0.42f, 10, Color.Lerp(col, MetalDark, 0.6f), false);
                    lp.Prism(c2, 0.125f, z - 0.28f, z - 0.27f, 10, Color.Lerp(col, MetalDark, 0.6f), false);
                    lp.Prism(c2, 0.08f, z - 0.52f, z - 0.48f, 10, MetalDark);
                    lp.Bar(new Vector3(p.x, p.y, -(z - 0.52f)), new Vector3(p.x, p.y, -(z - 0.62f)), 0.025f, col * 0.8f + new Color(0, 0, 0, 0.2f));
                }
                prev = p;
            }
        }
    }
}
