using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// Tall towers ringing each district on the city beyond its map, seen from street level in VR: lit window grids,
    /// vertical neon strips and antenna crowns that close the lanes in under the rain. The window's overhead camera
    /// never shows them (it keeps its low roofscape). Placed by a fixed seed on the solid cells around the map, so every
    /// visit shows the same skyline; change the rows, spacing or heights below to thin or raise it.
    /// </summary>
    public sealed partial class MarketWorld
    {
        GameObject skyline;

        /// <summary>Shows the street-level skyline (VR) or hides it (the window's view).</summary>
        public void SetSkyline(bool on)
        {
            if (on && skyline == null) BuildSkyline();
            if (skyline != null) skyline.SetActive(on);
        }

        void BuildSkyline()
        {
            var lp = new LowPoly();
            // Two rows around the map: a nearer one of mid-rise blocks and a taller one behind it.
            Ring(lp, 3.5f, 5.5f, 8f, 15f, 11);
            Ring(lp, 8.5f, 6.5f, 14f, 28f, 23);
            AddMesh("Skyline", lp, WorldLook.Props);
            skyline = root.Find("Skyline").gameObject;
        }

        void Ring(LowPoly lp, float out_, float step, float minH, float maxH, int seed)
        {
            var w = layout.Width;
            var h = layout.Height;
            var x0 = -out_;
            var y0 = -out_;
            var x1 = w + out_;
            var y1 = h + out_;
            var perimeter = 2f * ((x1 - x0) + (y1 - y0));
            var n = Mathf.FloorToInt(perimeter / step);
            for (var i = 0; i < n; i++)
            {
                var t = (i + 0.5f) * step;
                Vector2 c;
                if (t < x1 - x0) c = new Vector2(x0 + t, y0);
                else if ((t -= x1 - x0) < y1 - y0) c = new Vector2(x1, y0 + t);
                else if ((t -= y1 - y0) < x1 - x0) c = new Vector2(x1 - t, y1);
                else c = new Vector2(x0, y1 - (t - (x1 - x0)));
                var r = Hash(i, seed, 3);
                c += new Vector2((r % 100 - 50) * 0.02f, (r / 100 % 100 - 50) * 0.02f);
                var size = new Vector2(2.6f + r % 3 * 0.8f, 2.6f + r / 7 % 3 * 0.8f);
                if (!SolidUnder(c, size)) continue;
                var height = Mathf.Lerp(minH, maxH, (r / 13 % 100) / 99f);
                Tower(lp, c, size, height, r);
            }
        }

        /// <summary>True when the whole footprint stands on the city's blocks (never on a street or the water).</summary>
        bool SolidUnder(Vector2 c, Vector2 size)
        {
            for (var x = Mathf.FloorToInt(c.x - size.x * 0.5f); x <= Mathf.FloorToInt(c.x + size.x * 0.5f); x++)
                for (var y = Mathf.FloorToInt(c.y - size.y * 0.5f); y <= Mathf.FloorToInt(c.y + size.y * 0.5f); y++)
                {
                    var gx = x + Apron;
                    var gy = y + Apron;
                    if (gx < 0 || gy < 0 || gx >= gridW || gy >= gridH) continue;
                    if (heights[gx, gy] <= 0f) return false;
                }
            return true;
        }

        static readonly Color TowerBody = new Color(0.11f, 0.1f, 0.19f);
        static readonly Color TowerTrim = new Color(0.07f, 0.06f, 0.12f);
        static readonly Color[] TowerWindows =
        {
            new Color(1f, 0.78f, 0.45f), new Color(1f, 0.66f, 0.36f), new Color(0.55f, 0.86f, 1f), new Color(1f, 0.45f, 0.82f),
        };

        void Tower(LowPoly lp, Vector2 c, Vector2 size, float height, int seed)
        {
            var min = new Vector3(c.x - size.x * 0.5f, c.y - size.y * 0.5f, 0f);
            lp.Box(min, new Vector3(size.x, size.y, height), TowerBody);
            // A setback crown and a parapet line.
            var crown = height + 1.2f + seed % 3 * 0.6f;
            lp.Box(new Vector3(min.x + size.x * 0.2f, min.y + size.y * 0.2f, height), new Vector3(size.x * 0.6f, size.y * 0.6f, crown - height), TowerTrim);
            lp.Box(new Vector3(min.x - 0.08f, min.y - 0.08f, height - 0.25f), new Vector3(size.x + 0.16f, size.y + 0.16f, 0.25f), TowerTrim);
            // Antenna with its red warning light.
            var top = new Vector2(c.x + (seed % 5 - 2) * 0.2f, c.y);
            lp.Bar(new Vector3(top.x, top.y, -crown), new Vector3(top.x, top.y, -(crown + 2.5f)), 0.1f, TowerTrim);
            lp.Box(new Vector3(top.x - 0.12f, top.y - 0.12f, crown + 2.5f), new Vector3(0.24f, 0.24f, 0.24f), new Color(1f, 0.16f, 0.22f));

            // Window grids on all four faces: a third of them lit, in warm and neon tones.
            for (var face = 0; face < 4; face++)
            {
                var along = face % 2 == 0 ? size.x : size.y;
                var cols = Mathf.Max(2, Mathf.FloorToInt(along / 0.9f));
                var rows = Mathf.FloorToInt((height - 1.2f) / 1.1f);
                for (var row = 0; row < rows; row++)
                    for (var col = 0; col < cols; col++)
                    {
                        var k = Hash(seed + face * 31 + col, row, 17);
                        if (k % 100 > 32) continue;
                        var u = (col + 0.5f) / cols * along - along * 0.5f;
                        var z0 = 1.0f + row * 1.1f;
                        Window(lp, c, size, face, u, z0, TowerWindows[k / 100 % TowerWindows.Length]);
                    }
            }
            // A vertical neon strip on some towers, facing the market.
            if (seed % 5 < 2)
            {
                var neon = seed % 2 == 0 ? NeonMagenta : NeonCyan;
                var face = Mathf.Abs(c.x - layout.Width * 0.5f) / layout.Width > Mathf.Abs(c.y - layout.Height * 0.5f) / layout.Height
                    ? (c.x > layout.Width * 0.5f ? 3 : 1) : (c.y > layout.Height * 0.5f ? 0 : 2);
                var z0 = height * 0.35f;
                var z1 = height * 0.85f;
                Strip(lp, c, size, face, (seed % 3 - 1) * size.x * 0.25f, z0, z1, neon);
            }
        }

        /// <summary>The outward point and right-hand direction of a face (0 south, 1 east, 2 north, 3 west).</summary>
        static void Face(Vector2 c, Vector2 size, int face, out Vector3 centre, out Vector3 right)
        {
            const float lift = 0.03f;
            switch (face)
            {
                case 0: centre = new Vector3(c.x, c.y - size.y * 0.5f - lift, 0); right = Vector3.right; break;
                case 1: centre = new Vector3(c.x + size.x * 0.5f + lift, c.y, 0); right = Vector3.up; break;
                case 2: centre = new Vector3(c.x, c.y + size.y * 0.5f + lift, 0); right = Vector3.left; break;
                default: centre = new Vector3(c.x - size.x * 0.5f - lift, c.y, 0); right = Vector3.down; break;
            }
        }

        static void Window(LowPoly lp, Vector2 c, Vector2 size, int face, float u, float z0, Color col)
        {
            Face(c, size, face, out var centre, out var right);
            var p = centre + right * u;
            var hw = right * 0.18f;
            lp.Quad(p - hw + Vector3.back * z0, p + hw + Vector3.back * z0, p + hw + Vector3.back * (z0 + 0.55f), p - hw + Vector3.back * (z0 + 0.55f), col);
        }

        static void Strip(LowPoly lp, Vector2 c, Vector2 size, int face, float u, float z0, float z1, Color col)
        {
            Face(c, size, face, out var centre, out var right);
            var p = centre + right * u;
            var hw = right * 0.22f;
            lp.Quad(p - hw + Vector3.back * z0, p + hw + Vector3.back * z0, p + hw + Vector3.back * z1, p - hw + Vector3.back * z1, col);
        }
    }
}
