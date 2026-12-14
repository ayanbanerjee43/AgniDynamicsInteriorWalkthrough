using System.Collections.Generic;
using UnityEngine;

namespace FlatWalkthrough
{
    /// <summary>Procedural meshes: boxes with metre-based UVs, cylinders and spheres.</summary>
    public static class MeshUtil
    {
        static readonly Dictionary<Vector3, Mesh> boxCache = new Dictionary<Vector3, Mesh>();
        static Mesh cylinder, sphere;

        /// <summary>Forget cached meshes (the editor calls this before rebuilding the scene).</summary>
        public static void ClearCaches()
        {
            boxCache.Clear();
            roundCache.Clear();
            cylinder = null;
            sphere = null;
            quad = null;
        }

        /// <summary>Box centred on the origin. UVs are in metres (plus uvOrigin) so textures
        /// keep a constant real-world scale and line up across neighbouring wall pieces.</summary>
        public static Mesh Box(Vector3 size, Vector3 uvOrigin)
        {
            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);
            Vector3 h = size * 0.5f;
            Face(Vector3.right, Vector3.forward, Vector3.up, h, uvOrigin, verts, norms, uvs, tris);
            Face(Vector3.left, Vector3.forward, Vector3.up, h, uvOrigin, verts, norms, uvs, tris);
            Face(Vector3.up, Vector3.right, Vector3.forward, h, uvOrigin, verts, norms, uvs, tris);
            Face(Vector3.down, Vector3.right, Vector3.forward, h, uvOrigin, verts, norms, uvs, tris);
            Face(Vector3.forward, Vector3.right, Vector3.up, h, uvOrigin, verts, norms, uvs, tris);
            Face(Vector3.back, Vector3.right, Vector3.up, h, uvOrigin, verts, norms, uvs, tris);
            var m = new Mesh();
            m.name = "Box";
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Cached box with local UVs (for furniture).</summary>
        public static Mesh Box(Vector3 size)
        {
            Mesh m;
            if (boxCache.TryGetValue(size, out m) && m != null) return m;
            m = Box(size, Vector3.zero);
            boxCache[size] = m;
            return m;
        }

        static readonly Dictionary<Vector4, Mesh> roundCache = new Dictionary<Vector4, Mesh>();
        static Mesh quad;

        /// <summary>Box with all edges rounded (radius r), smooth normals, metre UVs. Cached by size.</summary>
        public static Mesh RoundedBox(Vector3 size, float r, int seg = 3)
        {
            r = Mathf.Min(r, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.5f - 0.0005f);
            if (r <= 0.001f) return Box(size);
            var key = new Vector4(size.x, size.y, size.z, r);
            Mesh cached;
            if (roundCache.TryGetValue(key, out cached) && cached != null) return cached;

            Vector3 h = size * 0.5f;
            Vector3 inner = new Vector3(h.x - r, h.y - r, h.z - r);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3[] ns = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] us = { Vector3.forward, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.right };
            Vector3[] vs = { Vector3.up, Vector3.up, Vector3.forward, Vector3.forward, Vector3.up, Vector3.up };
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = ns[f], u = us[f], v = vs[f];
                float hu = Abs(h, u), hv = Abs(h, v), hn = Abs(h, n);
                float iu = Abs(inner, u), iv = Abs(inner, v);
                var su = Samples(hu, iu, seg);
                var sv = Samples(hv, iv, seg);
                int start = verts.Count;
                for (int j = 0; j < sv.Count; j++)
                    for (int i = 0; i < su.Count; i++)
                    {
                        Vector3 p = n * hn + u * su[i] + v * sv[j];
                        Vector3 c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 d = p - c;
                        Vector3 nn = d.sqrMagnitude > 1e-10f ? d.normalized : n;
                        Vector3 q = c + nn * r;
                        verts.Add(q);
                        norms.Add(nn);
                        uvs.Add(new Vector2(Vector3.Dot(q, u), Vector3.Dot(q, v)));
                    }
                int w = su.Count;
                for (int j = 0; j < sv.Count - 1; j++)
                    for (int i = 0; i < w - 1; i++)
                    {
                        int a = start + j * w + i, b = a + 1, c2 = a + w, d2 = c2 + 1;
                        Tri(tris, verts, a, c2, d2, n);
                        Tri(tris, verts, a, d2, b, n);
                    }
            }
            var m = new Mesh();
            m.name = "RoundedBox";
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            roundCache[key] = m;
            return m;
        }

        static List<float> Samples(float h, float inner, int seg)
        {
            var l = new List<float>();
            float r = h - inner;
            for (int k = 0; k <= seg; k++) l.Add(-h + r * (1f - Mathf.Cos(k / (float)seg * Mathf.PI * 0.5f)));
            if (inner > 0.0001f)
            {
                // a few interior samples keep large faces well tessellated for lighting
                int mid = Mathf.Clamp(Mathf.CeilToInt(inner * 2f / 0.5f), 1, 8);
                for (int k = 1; k < mid; k++) l.Add(-inner + 2f * inner * k / mid);
            }
            for (int k = seg; k >= 0; k--) l.Add(h - r * (1f - Mathf.Cos(k / (float)seg * Mathf.PI * 0.5f)));
            // remove duplicates (when inner == 0)
            var o = new List<float>();
            foreach (var x in l) if (o.Count == 0 || Mathf.Abs(x - o[o.Count - 1]) > 1e-5f) o.Add(x);
            return o;
        }

        /// <summary>Unit quad on the XZ plane facing up, UV 0..1.</summary>
        public static Mesh QuadXZ
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh();
                quad.name = "QuadXZ";
                quad.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) });
                quad.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                quad.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
                quad.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
                quad.RecalculateBounds();
                return quad;
            }
        }

        /// <summary>Flat quad of a given size on a plane facing +Z (for pictures), UV 0..1.</summary>
        public static Mesh QuadXY(float w, float h)
        {
            var m = new Mesh();
            m.name = "QuadXY";
            m.SetVertices(new List<Vector3> { new Vector3(-w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(w / 2, -h / 2, 0) });
            var n = Vector3.forward;
            m.SetNormals(new List<Vector3> { n, n, n, n });
            m.SetUVs(0, new List<Vector2> { new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0) });
            var t = new List<int>();
            var v = new List<Vector3> { new Vector3(-w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(w / 2, -h / 2, 0) };
            Tri(t, v, 0, 1, 2, n);
            Tri(t, v, 0, 2, 3, n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Pleated curtain: width along X, hanging from y=height down to 0, folds in Z.
        /// Double sided (two layers), UV in metres.</summary>
        public static Mesh Curtain(float width, float height, float foldDepth = 0.05f, float foldWidth = 0.12f)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int nx = Mathf.Max(8, Mathf.CeilToInt(width / foldWidth * 8f));
            int ny = 6;
            for (int side = 0; side < 2; side++)
            {
                int start = verts.Count;
                float sgn = side == 0 ? 1f : -1f;
                for (int j = 0; j <= ny; j++)
                {
                    float y = height * j / ny;
                    for (int i = 0; i <= nx; i++)
                    {
                        float x = -width / 2 + width * i / nx;
                        float ph = x / foldWidth * Mathf.PI * 2f;
                        float z = Mathf.Sin(ph) * foldDepth * 0.5f + sgn * 0.002f;
                        float dz = Mathf.Cos(ph) * foldDepth * 0.5f * Mathf.PI * 2f / foldWidth;
                        Vector3 nrm = new Vector3(-dz, 0f, 1f).normalized * sgn;
                        verts.Add(new Vector3(x, y, z));
                        norms.Add(nrm);
                        uvs.Add(new Vector2(x, y));
                    }
                }
                int w = nx + 1;
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        int a = start + j * w + i, b = a + 1, c = a + w, d = c + 1;
                        Vector3 o = new Vector3(0, 0, sgn);
                        Tri(tris, verts, a, c, d, o);
                        Tri(tris, verts, a, d, b, o);
                    }
            }
            var m = new Mesh();
            m.name = "Curtain";
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        static float Abs(Vector3 h, Vector3 axis)
        {
            return Mathf.Abs(h.x * axis.x) + Mathf.Abs(h.y * axis.y) + Mathf.Abs(h.z * axis.z);
        }

        static void Face(Vector3 n, Vector3 u, Vector3 v, Vector3 h, Vector3 uvOrigin,
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
        {
            Vector3 c = n * Abs(h, n);
            Vector3 du = u * Abs(h, u);
            Vector3 dv = v * Abs(h, v);
            int s = verts.Count;
            Vector3[] p = { c - du - dv, c - du + dv, c + du + dv, c + du - dv };
            for (int i = 0; i < 4; i++)
            {
                verts.Add(p[i]);
                norms.Add(n);
                Vector3 w = p[i] + uvOrigin;
                uvs.Add(new Vector2(Vector3.Dot(w, u), Vector3.Dot(w, v)));
            }
            if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) > 0f)
            {
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            }
            else
            {
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 1);
                tris.Add(s); tris.Add(s + 3); tris.Add(s + 2);
            }
        }

        static void Tri(List<int> tris, List<Vector3> v, int a, int b, int c, Vector3 outward)
        {
            Vector3 cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (cr.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(cr, outward) >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }

        /// <summary>Unit cylinder: diameter 1, height 1, centred on the origin, axis = Y.</summary>
        public static Mesh Cylinder
        {
            get
            {
                if (cylinder != null) return cylinder;
                const int seg = 28;
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v.Add(dir * 0.5f + Vector3.down * 0.5f); n.Add(dir); uv.Add(new Vector2(i / (float)seg * 3.14f, 0f));
                    v.Add(dir * 0.5f + Vector3.up * 0.5f); n.Add(dir); uv.Add(new Vector2(i / (float)seg * 3.14f, 1f));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                    Vector3 o = (v[a] + v[c]) * 0.5f; o.y = 0f;
                    Tri(t, v, a, b, c, o);
                    Tri(t, v, b, d, c, o);
                }
                for (int cap = 0; cap < 2; cap++)
                {
                    float y = cap == 0 ? 0.5f : -0.5f;
                    Vector3 nn = cap == 0 ? Vector3.up : Vector3.down;
                    int center = v.Count;
                    v.Add(new Vector3(0f, y, 0f)); n.Add(nn); uv.Add(new Vector2(0.5f, 0.5f));
                    int ring = v.Count;
                    for (int i = 0; i <= seg; i++)
                    {
                        float a = i / (float)seg * Mathf.PI * 2f;
                        v.Add(new Vector3(Mathf.Cos(a) * 0.5f, y, Mathf.Sin(a) * 0.5f)); n.Add(nn);
                        uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                    }
                    for (int i = 0; i < seg; i++) Tri(t, v, center, ring + i, ring + i + 1, nn);
                }
                cylinder = new Mesh();
                cylinder.name = "Cylinder";
                cylinder.SetVertices(v);
                cylinder.SetNormals(n);
                cylinder.SetUVs(0, uv);
                cylinder.SetTriangles(t, 0);
                cylinder.RecalculateBounds();
                return cylinder;
            }
        }

        /// <summary>Unit sphere: diameter 1, centred on the origin.</summary>
        public static Mesh Sphere
        {
            get
            {
                if (sphere != null) return sphere;
                const int lon = 24, lat = 14;
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int y = 0; y <= lat; y++)
                {
                    float th = y / (float)lat * Mathf.PI;
                    for (int x = 0; x <= lon; x++)
                    {
                        float ph = x / (float)lon * Mathf.PI * 2f;
                        var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                        v.Add(d * 0.5f); n.Add(d); uv.Add(new Vector2(x / (float)lon, 1f - y / (float)lat));
                    }
                }
                for (int y = 0; y < lat; y++)
                    for (int x = 0; x < lon; x++)
                    {
                        int a = y * (lon + 1) + x, b = a + 1, c = a + lon + 1, d = c + 1;
                        Vector3 o = (v[a] + v[b] + v[c] + v[d]) * 0.25f;
                        Tri(t, v, a, b, d, o);
                        Tri(t, v, a, d, c, o);
                    }
                sphere = new Mesh();
                sphere.name = "Sphere";
                sphere.SetVertices(v);
                sphere.SetNormals(n);
                sphere.SetUVs(0, uv);
                sphere.SetTriangles(t, 0);
                sphere.RecalculateBounds();
                return sphere;
            }
        }
    }
}
