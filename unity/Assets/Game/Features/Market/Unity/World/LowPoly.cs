using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Market.Unity
{
    /// <summary>
    /// A chunky low-poly mesh made of flat-shaded, vertex-coloured pieces (boxes, n-sided prisms, cones) in world space,
    /// where up is −z. Used for the rooftop clutter of the city.
    /// </summary>
    public sealed class LowPoly
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        public int Count => v.Count;

        public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col)
        {
            var normal = Vector3.Cross(d - a, b - a).normalized;
            var i = v.Count;
            v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
            var lin = col.linear;
            for (var k = 0; k < 4; k++) { n.Add(normal); c.Add(lin); }
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 cc, Color col)
        {
            var normal = Vector3.Cross(cc - a, b - a).normalized;
            var i = v.Count;
            v.Add(a); v.Add(b); v.Add(cc);
            var lin = col.linear;
            for (var k = 0; k < 3; k++) { n.Add(normal); c.Add(lin); }
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>A box from <paramref name="min"/> (x, y, height of its bottom) with size (w, d, h); sides a little darker than the top.</summary>
        public void Box(Vector3 min, Vector3 size, Color col, Color? front = null)
        {
            float x0 = min.x, x1 = min.x + size.x, y0 = min.y, y1 = min.y + size.y, z0 = -min.z, z1 = -(min.z + size.z);
            var side = col * 0.78f;
            side.a = 1;
            var f = front ?? side;
            Quad(new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), col);   // top
            Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), f);     // south
            Quad(new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), side);  // east
            Quad(new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), side);  // west
            Quad(new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), side);  // north
        }

        /// <summary>An upright n-sided prism around a centre (x, y), from height h0 to h1.</summary>
        public void Prism(Vector2 centre, float radius, float h0, float h1, int sides, Color col, bool cap = true)
        {
            var side = col * 0.8f;
            side.a = 1;
            for (var i = 0; i < sides; i++)
            {
                var a0 = (i + 0.5f) / sides * Mathf.PI * 2f;
                var a1 = (i + 1.5f) / sides * Mathf.PI * 2f;
                var p0 = centre + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                var p1 = centre + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                var shade = Color.Lerp(side, col, 0.5f + 0.5f * Mathf.Sin((a0 + a1) * 0.5f - 0.6f) * -1f);
                shade.a = 1;
                Quad(new Vector3(p0.x, p0.y, -h0), new Vector3(p1.x, p1.y, -h0), new Vector3(p1.x, p1.y, -h1), new Vector3(p0.x, p0.y, -h1), shade);
                if (cap) Tri(new Vector3(centre.x, centre.y, -h1), new Vector3(p0.x, p0.y, -h1), new Vector3(p1.x, p1.y, -h1), col);
            }
        }

        /// <summary>A cone (or pyramid when few sides) from a ring at height h0 to a point at h1.</summary>
        public void Cone(Vector2 centre, float radius, float h0, float h1, int sides, Color col)
        {
            for (var i = 0; i < sides; i++)
            {
                var a0 = (i + 0.5f) / sides * Mathf.PI * 2f;
                var a1 = (i + 1.5f) / sides * Mathf.PI * 2f;
                var p0 = centre + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                var p1 = centre + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                var shade = Color.Lerp(col * 0.75f, col, 0.5f - 0.5f * Mathf.Sin((a0 + a1) * 0.5f - 0.6f));
                shade.a = 1;
                Tri(new Vector3(p0.x, p0.y, -h0), new Vector3(p1.x, p1.y, -h0), new Vector3(centre.x, centre.y, -h1), shade);
            }
        }

        /// <summary>A thin bar between two points (cables, rails, struts).</summary>
        public void Bar(Vector3 a, Vector3 b, float thick, Color col)
        {
            var dir = (b - a).normalized;
            var side = Vector3.Cross(dir, Vector3.back);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            side = side.normalized * thick * 0.5f;
            var up = Vector3.Cross(side, dir).normalized * thick * 0.5f;
            Quad(a - side + up, b - side + up, b + side + up, a + side + up, col);
            var dark = col * 0.7f;
            dark.a = 1;
            Quad(a - side - up, b - side - up, b - side + up, a - side + up, dark);
            Quad(a + side + up, b + side + up, b + side - up, a + side - up, dark);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
