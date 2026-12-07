using System.Collections.Generic;
using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Small low-poly meshes built in code (no model files needed), shared by the character
    /// styling and the environment styling.
    /// </summary>
    public static class ProceduralShapes
    {
        private static Mesh dome;
        private static Mesh gem;

        /// <summary>A half sphere (radius 1, height 1, open at the bottom), visible from both sides.</summary>
        public static Mesh Dome()
        {
            if (dome != null) return dome;

            const int segments = 18;
            const int rings = 7;

            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float phi = r / (float)rings * Mathf.PI * 0.5f;
                float y = Mathf.Cos(phi);
                float radius = Mathf.Sin(phi);

                for (int s = 0; s <= segments; s++)
                {
                    float theta = s / (float)segments * Mathf.PI * 2f;
                    Vector3 p = new Vector3(radius * Mathf.Cos(theta), y, radius * Mathf.Sin(theta));
                    verts.Add(p);
                    normals.Add(p.normalized);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s;
                    int b = a + segments + 1;
                    AddDoubleSidedQuad(tris, a, a + 1, b, b + 1);
                }
            }

            dome = Build("StyleDome", verts, normals, tris);
            return dome;
        }

        /// <summary>
        /// A truncated cone (like a skirt or a bag knot). The top ring is at y = 0 and the bottom ring
        /// at y = -height. Visible from both sides.
        /// </summary>
        public static Mesh Frustum(float topRadius, float bottomRadius, float height, int segments)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<int> tris = new List<int>();

            float slope = (bottomRadius - topRadius) / Mathf.Max(0.0001f, height);

            for (int ring = 0; ring < 2; ring++)
            {
                float radius = ring == 0 ? topRadius : bottomRadius;
                float y = ring == 0 ? 0f : -height;

                for (int s = 0; s <= segments; s++)
                {
                    float theta = s / (float)segments * Mathf.PI * 2f;
                    float cx = Mathf.Cos(theta);
                    float cz = Mathf.Sin(theta);
                    verts.Add(new Vector3(cx * radius, y, cz * radius));
                    normals.Add(new Vector3(cx, slope, cz).normalized);
                }
            }

            for (int s = 0; s < segments; s++)
            {
                int a = s;
                int b = s + segments + 1;
                AddDoubleSidedQuad(tris, a, a + 1, b, b + 1);
            }

            return Build("StyleFrustum", verts, normals, tris);
        }

        /// <summary>A flat-shaded, 20-sided "gem" (icosahedron) with radius 1. Used for blossoms, berries and flower heads.</summary>
        public static Mesh Gem()
        {
            if (gem != null) return gem;

            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] v =
            {
                new Vector3(-1f,  t, 0f), new Vector3( 1f,  t, 0f), new Vector3(-1f, -t, 0f), new Vector3( 1f, -t, 0f),
                new Vector3(0f, -1f,  t), new Vector3(0f,  1f,  t), new Vector3(0f, -1f, -t), new Vector3(0f,  1f, -t),
                new Vector3( t, 0f, -1f), new Vector3( t, 0f,  1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f,  1f)
            };
            for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized;

            int[] f =
            {
                0, 11, 5,   0, 5, 1,    0, 1, 7,    0, 7, 10,   0, 10, 11,
                1, 5, 9,    5, 11, 4,   11, 10, 2,  10, 7, 6,   7, 1, 8,
                3, 9, 4,    3, 4, 2,    3, 2, 6,    3, 6, 8,    3, 8, 9,
                4, 9, 5,    2, 4, 11,   6, 2, 10,   8, 6, 7,    9, 8, 1
            };

            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int i = 0; i < f.Length; i += 3)
            {
                Vector3 a = v[f[i]];
                Vector3 b = v[f[i + 1]];
                Vector3 c = v[f[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                // make sure the face normal points away from the center
                if (Vector3.Dot(n, a + b + c) < 0f) n = -n;

                int baseIndex = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                normals.Add(n); normals.Add(n); normals.Add(n);

                // both windings, so it is always visible
                tris.Add(baseIndex); tris.Add(baseIndex + 1); tris.Add(baseIndex + 2);
                tris.Add(baseIndex); tris.Add(baseIndex + 2); tris.Add(baseIndex + 1);
            }

            gem = Build("StyleGem", verts, normals, tris);
            return gem;
        }

        private static void AddDoubleSidedQuad(List<int> tris, int a, int a1, int b, int b1)
        {
            tris.Add(a); tris.Add(b); tris.Add(a1);
            tris.Add(a1); tris.Add(b); tris.Add(b1);

            tris.Add(a); tris.Add(a1); tris.Add(b);
            tris.Add(a1); tris.Add(b1); tris.Add(b);
        }

        private static Mesh Build(string meshName, List<Vector3> verts, List<Vector3> normals, List<int> tris)
        {
            Mesh mesh = new Mesh();
            mesh.name = meshName;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
