using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// The VR pieces' meshes, made in code: a headset motion controller (in its grip space: +z forward, +y up, metres),
    /// the pointer ray, its reticle, the teleport mark and the flat panel quad, plus the comfort vignette's falloff.
    /// </summary>
    public static class XrMeshes
    {
        static readonly Color Shell = Palette.Hex(0xe9e4f2);
        static readonly Color Face = Palette.Hex(0x2b2740);
        static readonly Color Stick = Palette.Hex(0x15131f);
        static readonly Color Accent = Palette.Hex(0xf89537);
        static readonly Color Ring = Palette.Hex(0xd6d0e6);

        sealed class Builder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Color> c = new List<Color>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col)
            {
                var normal = Vector3.Cross(b - a, d - a).normalized;
                var i = v.Count;
                v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
                var lin = col.linear;
                lin.a = col.a;
                for (var k = 0; k < 4; k++) { n.Add(normal); c.Add(lin); }
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                t.Add(i); t.Add(i + 2); t.Add(i + 1);
                t.Add(i); t.Add(i + 3); t.Add(i + 2);
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 cc, Color col)
            {
                var normal = Vector3.Cross(b - a, cc - a).normalized;
                var i = v.Count;
                v.Add(a); v.Add(b); v.Add(cc);
                var lin = col.linear;
                lin.a = col.a;
                for (var k = 0; k < 3; k++) { n.Add(normal); c.Add(lin); uv.Add(Vector2.zero); }
                t.Add(i); t.Add(i + 2); t.Add(i + 1);
            }

            /// <summary>An n-sided tube from a to b (radius r0 at a, r1 at b), capped at both ends.</summary>
            public void Tube(Vector3 a, Vector3 b, float r0, float r1, int sides, Color col, Color? capColor = null, Vector3? upHint = null)
            {
                var axis = (b - a).normalized;
                var side = Vector3.Cross(axis, upHint ?? Vector3.up);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(axis, Vector3.forward);
                side.Normalize();
                var up = Vector3.Cross(side, axis);
                var cap = capColor ?? col;
                var end = col * 0.8f;
                end.a = col.a;
                for (var i = 0; i < sides; i++)
                {
                    var a0 = (i + 0.5f) / sides * Mathf.PI * 2f;
                    var a1 = (i + 1.5f) / sides * Mathf.PI * 2f;
                    var d0 = side * Mathf.Cos(a0) + up * Mathf.Sin(a0);
                    var d1 = side * Mathf.Cos(a1) + up * Mathf.Sin(a1);
                    var shade = Color.Lerp(col * 0.72f, col, 0.5f + 0.5f * Mathf.Sin((a0 + a1) * 0.5f));
                    shade.a = col.a;
                    Quad(a + d0 * r0, b + d0 * r1, b + d1 * r1, a + d1 * r0, shade);
                    Tri(b, b + d1 * r1, b + d0 * r1, cap);
                    Tri(a, a + d0 * r0, a + d1 * r0, end);
                }
            }

            /// <summary>A ring of a round bar: centre, the ring's plane normal, radius, bar thickness, an arc in degrees.</summary>
            public void Hoop(Vector3 centre, Vector3 normal, Vector3 start, float radius, float thick, float arc, int segs, Color col)
            {
                normal.Normalize();
                var u = Vector3.ProjectOnPlane(start, normal).normalized;
                var w = Vector3.Cross(normal, u);
                for (var i = 0; i < segs; i++)
                {
                    var a0 = arc * i / segs * Mathf.Deg2Rad;
                    var a1 = arc * (i + 1) / segs * Mathf.Deg2Rad;
                    var p0 = centre + (u * Mathf.Cos(a0) + w * Mathf.Sin(a0)) * radius;
                    var p1 = centre + (u * Mathf.Cos(a1) + w * Mathf.Sin(a1)) * radius;
                    Tube(p0, p1, thick, thick, 6, col, null, normal);
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetColors(c);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.one * 2f);
                return mesh;
            }
        }

        /// <summary>A right-hand motion controller: grip handle, face with thumbstick and two buttons, trigger, tracking ring.</summary>
        public static Mesh Controller()
        {
            var b = new Builder();
            // The grip, slightly tapered, running back and down from the face.
            b.Tube(new Vector3(0, -0.012f, -0.075f), new Vector3(0, 0.004f, 0.03f), 0.016f, 0.021f, 8, Shell, Shell);
            // The face: a wider rounded head with a dark top plate.
            b.Tube(new Vector3(0, 0.006f, 0.022f), new Vector3(0, 0.012f, 0.078f), 0.024f, 0.022f, 10, Shell, Shell);
            b.Tube(new Vector3(0, 0.024f, 0.03f), new Vector3(0, 0.03f, 0.074f), 0.016f, 0.015f, 10, Face, Face, Vector3.up);
            // Thumbstick: a short post and a dished cap.
            b.Tube(new Vector3(0.002f, 0.03f, 0.058f), new Vector3(0.002f, 0.04f, 0.058f), 0.004f, 0.004f, 6, Stick, Stick, Vector3.forward);
            b.Tube(new Vector3(0.002f, 0.04f, 0.058f), new Vector3(0.002f, 0.045f, 0.058f), 0.0095f, 0.0085f, 10, Stick, Palette.Hex(0x3a3550), Vector3.forward);
            // Two face buttons (A and B on the right hand), in the accent colour.
            b.Tube(new Vector3(-0.009f, 0.031f, 0.041f), new Vector3(-0.009f, 0.035f, 0.041f), 0.0045f, 0.0045f, 8, Accent, Accent, Vector3.forward);
            b.Tube(new Vector3(0.009f, 0.031f, 0.037f), new Vector3(0.009f, 0.035f, 0.037f), 0.0045f, 0.0045f, 8, Accent, Accent, Vector3.forward);
            // Trigger under the front.
            b.Tube(new Vector3(0, -0.012f, 0.07f), new Vector3(0, -0.03f, 0.058f), 0.009f, 0.007f, 6, Face, Face, Vector3.forward);
            // The tracking ring arcing over the face, held by two struts.
            var centre = new Vector3(0, 0.028f, 0.074f);
            var normal = new Vector3(0, 0.55f, 1f);
            b.Hoop(centre, normal, Vector3.right, 0.048f, 0.0055f, 360f, 24, Ring);
            b.Hoop(centre + normal.normalized * 0.002f, normal, Vector3.right, 0.0485f, 0.0022f, 180f, 12, Accent);
            b.Tube(new Vector3(-0.02f, 0.012f, 0.05f), centre + new Vector3(-0.044f, -0.012f, 0.004f), 0.004f, 0.004f, 6, Ring);
            b.Tube(new Vector3(0.02f, 0.012f, 0.05f), centre + new Vector3(0.044f, -0.012f, 0.004f), 0.004f, 0.004f, 6, Ring);
            return b.Build("VR controller");
        }

        /// <summary>The left hand's controller: the right one mirrored across its own x.</summary>
        public static Mesh Mirror(Mesh source)
        {
            var mesh = Object.Instantiate(source);
            mesh.name = "VR controller (left)";
            var v = mesh.vertices;
            var n = mesh.normals;
            for (var i = 0; i < v.Length; i++)
            {
                v[i].x = -v[i].x;
                n[i].x = -n[i].x;
            }
            mesh.vertices = v;
            mesh.normals = n;
            var t = mesh.triangles;
            for (var i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            mesh.triangles = t;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The pointer ray: two crossed strips along +z from 0 to 1, bright at the hand and thinning out.</summary>
        public static Mesh Beam()
        {
            const float w = 0.0035f;
            var near = Color.white;
            var far = new Color(1, 1, 1, 0.25f);
            var mesh = new Mesh { name = "VR ray" };
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            foreach (var side in new[] { Vector3.right, Vector3.up })
            {
                var i = verts.Count;
                verts.Add(-side * w); verts.Add(side * w); verts.Add(side * w * 0.4f + Vector3.forward); verts.Add(-side * w * 0.4f + Vector3.forward);
                cols.Add(near); cols.Add(near); cols.Add(far); cols.Add(far);
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, new List<Vector2> { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero });
            mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(new Vector3(0, 0, 0.5f), new Vector3(2, 2, 3));
            return mesh;
        }

        /// <summary>The reticle where a ray lands: a dot inside a thin ring, radius 1 in its xy plane.</summary>
        public static Mesh Reticle()
        {
            var b = new Builder();
            Disc(b, 0f, 0.45f, 16, Color.white);
            Disc(b, 0.72f, 1f, 24, new Color(1, 1, 1, 0.85f));
            return b.Build("VR reticle");
        }

        /// <summary>The teleport mark lying on the street: a ring, a dot and four short ticks, radius 1.</summary>
        public static Mesh TeleportMark()
        {
            var b = new Builder();
            Disc(b, 0.78f, 1f, 32, Color.white);
            Disc(b, 0f, 0.18f, 12, new Color(1, 1, 1, 0.9f));
            for (var k = 0; k < 4; k++)
            {
                var a = k * Mathf.PI * 0.5f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var s = new Vector3(-d.y, d.x, 0) * 0.06f;
                b.Quad(d * 0.42f - s, d * 0.62f - s, d * 0.62f + s, d * 0.42f + s, new Color(1, 1, 1, 0.8f));
            }
            return b.Build("VR teleport mark");
        }

        static void Disc(Builder b, float inner, float outer, int segs, Color col)
        {
            for (var i = 0; i < segs; i++)
            {
                var a0 = i * Mathf.PI * 2f / segs;
                var a1 = (i + 1) * Mathf.PI * 2f / segs;
                var o0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0);
                var o1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                if (inner <= 0f) b.Tri(Vector3.zero, o0 * outer, o1 * outer, col);
                else b.Quad(o0 * inner, o0 * outer, o1 * outer, o1 * inner, col);
            }
        }

        /// <summary>A unit quad in its xy plane facing −z (seen from behind its +z), uv 0..1 left-to-right, bottom-to-top.</summary>
        public static Mesh Quad()
        {
            var mesh = new Mesh { name = "VR quad" };
            mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            return mesh;
        }

        /// <summary>The comfort vignette: clear in the middle, darkening smoothly to the edges.</summary>
        public static Texture2D VignetteTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "VR vignette", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pix = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / size;
                    var a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 0.46f, d));
                    pix[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(pix);
            tex.Apply(false, true);
            return tex;
        }
    }
}
