using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    public static class MeshUtil
    {
        private static Mesh _cube;
        private static Mesh _quad;
        private static Mesh _sphere;
        private static Mesh _cylinder;

        public static GameObject CreateMeshObj(string name, Mesh mesh, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static Mesh Cube => _cube != null ? _cube : (_cube = BuildCube());
        public static Mesh Quad => _quad != null ? _quad : (_quad = BuildQuad());
        public static Mesh Sphere => _sphere != null ? _sphere : (_sphere = BuildSphere(12, 16));
        public static Mesh Cylinder => _cylinder != null ? _cylinder : (_cylinder = BuildCylinder(16));

        private static Mesh BuildCube()
        {
            Vector3[] p = {
                new Vector3(-0.5f,-0.5f, 0.5f), new Vector3( 0.5f,-0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f),
                new Vector3( 0.5f,-0.5f,-0.5f), new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f),
                new Vector3(-0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f),
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f, 0.5f), new Vector3(-0.5f,-0.5f, 0.5f),
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f,-0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f,-0.5f),
                new Vector3( 0.5f,-0.5f, 0.5f), new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f, 0.5f),
            };
            Vector3[] n = {
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.back,    Vector3.back,    Vector3.back,    Vector3.back,
                Vector3.up,      Vector3.up,      Vector3.up,      Vector3.up,
                Vector3.down,    Vector3.down,    Vector3.down,    Vector3.down,
                Vector3.left,    Vector3.left,    Vector3.left,    Vector3.left,
                Vector3.right,   Vector3.right,   Vector3.right,   Vector3.right,
            };
            Vector2[] uv = new Vector2[24];
            int[] t = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int v = f * 4, i = f * 6;
                uv[v+0] = new Vector2(0,0); uv[v+1] = new Vector2(1,0); uv[v+2] = new Vector2(1,1); uv[v+3] = new Vector2(0,1);
                t[i+0] = v; t[i+1] = v+2; t[i+2] = v+1;
                t[i+3] = v; t[i+4] = v+3; t[i+5] = v+2;
            }
            var m = new Mesh { name = "ProcCube" };
            m.vertices = p; m.normals = n; m.uv = uv; m.triangles = t;
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildQuad()
        {
            var m = new Mesh { name = "ProcQuad" };
            m.vertices = new[] {
                new Vector3(-0.5f,-0.5f,0f), new Vector3(0.5f,-0.5f,0f),
                new Vector3(0.5f, 0.5f,0f),  new Vector3(-0.5f,0.5f,0f)
            };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.uv = new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSphere(int lat, int lon)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int y = 0; y <= lat; y++)
            {
                float v = (float)y / lat;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = (float)x / lon;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(dir * 0.5f);
                    norms.Add(dir);
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = lon + 1;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = y * stride + x;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            var m = new Mesh { name = "ProcSphere" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCylinder(int segs)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            // Side ring
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                Vector3 n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(new Vector3(n.x * 0.5f, -0.5f, n.z * 0.5f)); norms.Add(n);
                verts.Add(new Vector3(n.x * 0.5f,  0.5f, n.z * 0.5f)); norms.Add(n);
            }
            for (int i = 0; i < segs; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b+1); tris.Add(b+3);
                tris.Add(b); tris.Add(b+3); tris.Add(b+2);
            }
            // Top & bottom caps
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f)); norms.Add(Vector3.up);
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0.5f, Mathf.Sin(a) * 0.5f)); norms.Add(Vector3.up);
            }
            for (int i = 0; i < segs; i++) { tris.Add(topCenter); tris.Add(topCenter + 1 + i + 1); tris.Add(topCenter + 1 + i); }

            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f)); norms.Add(Vector3.down);
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f)); norms.Add(Vector3.down);
            }
            for (int i = 0; i < segs; i++) { tris.Add(botCenter); tris.Add(botCenter + 1 + i); tris.Add(botCenter + 1 + i + 1); }

            var m = new Mesh { name = "ProcCylinder" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
