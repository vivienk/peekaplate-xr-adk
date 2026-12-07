using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Market.Unity
{
    /// <summary>The district's buildings as chunky 3D blocks raised from the map's solid cells, skinned with its facade tiles.</summary>
    public sealed partial class MarketWorld
    {
        /// <summary>Cells of extra city around the map, so the view never looks off the edge of the world.</summary>
        const int Apron = 12;
        /// <summary>Wall fronts are three tiles tall, as the facade tiles draw them (shop row, windows, upper windows).</summary>
        const float FrontHeight = 3f;

        float[,] heights;
        int gridW, gridH;

        /// <summary>Height of the block at a map cell (0 for street and water; cells outside the map continue the edge).</summary>
        public float BlockHeight(int cx, int cy)
        {
            var gx = cx + Apron;
            var gy = cy + Apron;
            if (heights == null || gx < 0 || gy < 0 || gx >= gridW || gy >= gridH) return 0f;
            return heights[gx, gy];
        }

        bool BlockAt(int cx, int cy)
        {
            var x = Mathf.Clamp(cx, 0, layout.Width - 1);
            var y = Mathf.Clamp(cy, 0, layout.Height - 1);
            if (layout.IsWater(x, y) || IsStorefrontCell(cx, cy)) return false;
            if (cx != x || cy != y)
            {
                // Beyond the map: open street on the camera's side, so nothing stands between it and the market;
                // elsewhere streets that reach the edge continue as lanes and everything else is city.
                return layout.IsSolidCell(x, y) || cy < 0;
            }
            return layout.IsSolidCell(cx, cy);
        }

        static int Hash(int a, int b, int c = 0)
        {
            unchecked
            {
                var h = a * 73856093 ^ b * 19349663 ^ c * 83492791;
                h ^= h >> 13;
                h *= 0x5bd1e995;
                return (h ^ (h >> 15)) & 0x7fffffff;
            }
        }

        void ComputeHeights()
        {
            gridW = layout.Width + Apron * 2;
            gridH = layout.Height + Apron * 2;
            heights = new float[gridW, gridH];
            var solid = new bool[gridW, gridH];
            for (var gx = 0; gx < gridW; gx++)
                for (var gy = 0; gy < gridH; gy++)
                    solid[gx, gy] = BlockAt(gx - Apron, gy - Apron);
            for (var gx = 0; gx < gridW; gx++)
                for (var gy = 0; gy < gridH; gy++)
                {
                    if (!solid[gx, gy]) continue;
                    var ds = 0;
                    while (gy - ds >= 0 && solid[gx, gy - ds]) ds++;
                    if (gy - ds < 0) ds = 99;
                    var dn = 0;
                    while (gy + dn < gridH && solid[gx, gy + dn]) dn++;
                    if (gy + dn >= gridH) dn = 99;
                    float h = FrontHeight;
                    // Deeper into a block the city steps up in tiers, never right behind a street it would hide.
                    var m = Mathf.Min(ds - 3, dn - 1);
                    if (m >= 2) h += 1.5f;
                    if (m >= 4) h += 1.5f;
                    if (m >= 6) h += 2f;
                    if (m >= 2 && Hash(gx / 4, gy / 3) % 3 == 0) h += 1f;
                    if (m >= 5 && Hash(gx / 3, gy / 5, 7) % 4 == 0) h += 2f;
                    // The city beyond the map stays low enough not to lean over the view's edges.
                    var outside = gx < Apron || gy < Apron || gx >= Apron + layout.Width || gy >= Apron + layout.Height;
                    // South of the map, on the camera's side, the city stays a low roofscape.
                    heights[gx, gy] = gy < Apron ? 1f : outside ? Mathf.Min(h, 4.5f) : h;
                }
        }

        void BuildBlocks()
        {
            ComputeHeights();
            var facadePath = (layout.FacadeTiles == "tiles-facade-pier" ? "world/tiles/" : "world/buildings/") + layout.FacadeTiles;
            var tex = art.Texture(facadePath);
            var b = new BlockMesh(tex.width, tex.height);
            var rng = new System.Random(11);
            int[] uppers = { 8, 9, 10, 11, 12, 13, 14, 15, 25, 26, 27, 28, 29, 12, 14, 8, 10 };
            for (var gx = 0; gx < gridW; gx++)
                for (var gy = 0; gy < gridH; gy++)
                {
                    var h = heights[gx, gy];
                    if (h <= 0) continue;
                    var cx = gx - Apron;
                    var cy = gy - Apron;
                    var inside = cx >= 0 && cy >= 0 && cx < layout.Width && cy < layout.Height;
                    float H(int dx, int dy)
                    {
                        var x = gx + dx;
                        var y = gy + dy;
                        return x < 0 || y < 0 || x >= gridW || y >= gridH ? h : heights[x, y];
                    }
                    // Roof: a parapet edge where the roof drops toward the camera, tiles of roof fill elsewhere.
                    var south = H(0, -1);
                    int roof;
                    if (south < h)
                    {
                        var l = H(-1, 0) == h && H(-1, -1) < h;
                        var r = H(1, 0) == h && H(1, -1) < h;
                        roof = !l ? 0 : !r ? 2 : 1;
                    }
                    else
                    {
                        var roll = Hash(gx, gy, 3) % 100;
                        roof = roll < 6 ? 4 : roll < 10 ? 5 : roll < 13 ? 6 : 3;
                    }
                    b.Top(cx, cy, h, roof);
                    // South face: the shop front above a street, upper windows on setbacks.
                    if (south < h)
                    {
                        var front = south <= 0f;
                        for (var z = south; z < h - 0.001f; z += 1f)
                        {
                            var band = Mathf.Min(1f, h - z);
                            var k = Mathf.RoundToInt(z);
                            int tile;
                            if (front && k < 3 && inside && cy + k < layout.Height && layout.IsSolidCell(cx, cy + k))
                            {
                                var painted = layout.FacadePaint != null ? layout.FacadePaint[cx, cy + k] : -1;
                                tile = painted >= 0 ? painted : FacadeTile(cx, cy + k, rng);
                                // The painted map puts roof tiles on rows a short block has no room for: show windows there.
                                if (tile <= 6 || tile == 7) tile = uppers[Hash(gx, gy, k) % uppers.Length];
                            }
                            else if (front && k == 0) tile = 19 + Hash(gx, gy) % 3;
                            else tile = uppers[Hash(gx, gy, k + 5) % uppers.Length];
                            b.Face(new Vector3(cx, cy, -z), new Vector3(1, 0, 0), band, Vector3.down, tile);
                        }
                    }
                    // East and west faces where a neighbour is lower.
                    var east = H(1, 0);
                    for (var z = east; z < h - 0.001f; z += 1f)
                        b.Face(new Vector3(cx + 1, cy, -z), new Vector3(0, 1, 0), Mathf.Min(1f, h - z), Vector3.right, uppers[Hash(gx, gy, (int)z + 11) % uppers.Length]);
                    var west = H(-1, 0);
                    for (var z = west; z < h - 0.001f; z += 1f)
                        b.Face(new Vector3(cx, cy + 1, -z), new Vector3(0, -1, 0), Mathf.Min(1f, h - z), Vector3.left, uppers[Hash(gx, gy, (int)z + 17) % uppers.Length]);
                    var north = H(0, 1);
                    for (var z = north; z < h - 0.001f; z += 1f)
                        b.Face(new Vector3(cx + 1, cy + 1, -z), Vector3.left, Mathf.Min(1f, h - z), Vector3.up,
                            uppers[Hash(gx, gy, (int)z + 23) % uppers.Length]);
                }
            var go = new GameObject("Blocks");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.Build("Blocks " + layout.District);
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(WorldLook.Blocks) { name = "Blocks " + layout.District, mainTexture = tex };
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // The street continues as dark ground under the apron of city around the map.
            var apron = new GameObject("ApronGround");
            apron.layer = WorldLook.FlatLayer;
            apron.transform.SetParent(root, false);
            var quad = new Mesh { name = "Apron" };
            float ax0 = -Apron, ay0 = -Apron, ax1 = layout.Width + Apron, ay1 = layout.Height + Apron;
            quad.vertices = new[] { new Vector3(ax0, ay0, 0.02f), new Vector3(ax1, ay0, 0.02f), new Vector3(ax1, ay1, 0.02f), new Vector3(ax0, ay1, 0.02f) };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            // Each cell beyond the map continues the edge cell it faces: lanes stay paved, the bay stays water.
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            apron.AddComponent<MeshFilter>().sharedMesh = quad;
            apron.AddComponent<MeshRenderer>();
            var am = new Material(WorldLook.Ground) { name = "Apron", mainTexture = ApronTexture() };
            am.SetColor("_Color", new Color(0.82f, 0.82f, 0.88f));
            apron.GetComponent<MeshRenderer>().sharedMaterial = am;
        }

        /// <summary>The ground around the map, one plain tile per cell: water where the edge it continues is water, else street.</summary>
        Texture2D ApronTexture()
        {
            var ground = art.Texture("world/tiles/" + layout.GroundTiles);
            var gPix = ground.GetPixels32();
            var water = layout.District == Game.Market.Logic.MarketDistricts.FoglinePier ? art.Texture("world/tiles/tiles-water") : null;
            var wPix = water != null ? water.GetPixels32() : null;
            int w = layout.Width + Apron * 2, h = layout.Height + Apron * 2;
            var pix = new Color32[w * 16 * h * 16];
            var rng = new System.Random(11);
            for (var gx = 0; gx < w; gx++)
                for (var gy = 0; gy < h; gy++)
                {
                    var x = Mathf.Clamp(gx - Apron, 0, layout.Width - 1);
                    var y = Mathf.Clamp(gy - Apron, 0, layout.Height - 1);
                    if (wPix != null && layout.IsWater(x, y))
                        Blit(wPix, water.width, water.height, rng.NextDouble() < 0.6 ? 7 : rng.Next(0, 4), pix, w * 16, gx, gy);
                    else
                        Blit(gPix, ground.width, ground.height, wPix != null && !layout.Steps[x, y] ? 19 + rng.Next(0, 2) : rng.Next(0, 4), pix, w * 16, gx, gy);
                }
            var tex = new Texture2D(w * 16, h * 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "ApronTiles" };
            tex.SetPixels32(pix);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>A soft dark blot on the street under someone, so they stand on it.</summary>
        void Shadow(Transform owner, float width)
        {
            owner.rotation = WorldLook.Billboard;
            var body = owner.GetComponent<SpriteRenderer>();
            if (body != null) body.sharedMaterial = WorldLook.People;
            var go = new GameObject("Shadow");
            go.transform.SetParent(owner, false);
            go.transform.rotation = Quaternion.identity;
            go.transform.position = new Vector3(owner.position.x, owner.position.y + 0.02f, -0.012f);
            go.layer = WorldLook.FlatLayer;
            go.transform.localScale = new Vector3(width * 1.1f, width * 0.55f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = art.Single("world/fx/glow-radial", 0.5f, 0.5f);
            sr.sharedMaterial = WorldLook.Soft;
            sr.color = new Color(0.02f, 0.01f, 0.06f, 0.55f);
            sr.sortingOrder = Order.Decal + 3;
        }

        /// <summary>Quads of tiles from one facade atlas (16 px tiles, rows read top to bottom).</summary>
        sealed class BlockMesh
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> tris = new List<int>();
            readonly float tw, th;
            readonly int cols;

            public BlockMesh(int texW, int texH)
            {
                tw = texW;
                th = texH;
                cols = texW / 16;
            }

            void TileUv(int tile, out Vector2 min, out Vector2 size)
            {
                var c = tile % cols;
                var r = tile / cols;
                min = new Vector2((c * 16 + 0.02f) / tw, (th - (r + 1) * 16 + 0.02f) / th);
                size = new Vector2(15.96f / tw, 15.96f / th);
            }

            public void Top(int cx, int cy, float h, int tile) => Top(new Vector3(cx, cy, -h), 1f, 1f, tile);

            public void Top(Vector3 o, float w, float d, int tile)
            {
                TileUv(tile, out var m, out var s);
                Quad(o, new Vector3(w, 0, 0), new Vector3(0, d, 0), new Vector3(0, 0, -1), m, new Vector2(s.x * w, s.y), d);
            }

            /// <summary>A vertical face from <paramref name="origin"/> (bottom-left as seen from outside) along <paramref name="along"/>, <paramref name="band"/> tall.</summary>
            public void Face(Vector3 origin, Vector3 along, float band, Vector3 normal, int tile, float width = 1f)
            {
                TileUv(tile, out var m, out var s);
                Quad(origin, along, new Vector3(0, 0, -band), normal, m, new Vector2(s.x * width, s.y), band);
            }

            void Quad(Vector3 o, Vector3 a, Vector3 b, Vector3 normal, Vector2 m, Vector2 s, float vFrac)
            {
                var i = v.Count;
                v.Add(o); v.Add(o + a); v.Add(o + a + b); v.Add(o + b);
                for (var k = 0; k < 4; k++) n.Add(normal);
                uv.Add(m);
                uv.Add(m + new Vector2(s.x, 0));
                uv.Add(m + new Vector2(s.x, s.y * vFrac));
                uv.Add(m + new Vector2(0, s.y * vFrac));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
