using UnityEngine;
using System.Collections.Generic;

public static class Icosphere
{
    // Alt bölme başına yüzey sayısı artar, yüksek subdiv CPU / GPU için sorun değildir.
    public static Mesh Create(int subdivisions)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Icosphere";

        // 12 temel vertex (icosahedron)
        List<Vector3> vertices = new List<Vector3>
        {
            new Vector3(-1,  t,  0),
            new Vector3( 1,  t,  0),
            new Vector3(-1, -t,  0),
            new Vector3( 1, -t,  0),

            new Vector3( 0, -1,  t),
            new Vector3( 0,  1,  t),
            new Vector3( 0, -1, -t),
            new Vector3( 0,  1, -t),

            new Vector3( t,  0, -1),
            new Vector3( t,  0,  1),
            new Vector3(-t,  0, -1),
            new Vector3(-t,  0,  1)
        };

        // Normalize
        for (int i = 0; i < vertices.Count; i++)
            vertices[i] = vertices[i].normalized;

        // 20 yüzlü icosahedron üçgenleri
        List<TriangleIndices> faces = new List<TriangleIndices>
        {
            new TriangleIndices(0, 11, 5),
            new TriangleIndices(0, 5, 1),
            new TriangleIndices(0, 1, 7),
            new TriangleIndices(0, 7, 10),
            new TriangleIndices(0, 10, 11),

            new TriangleIndices(1, 5, 9),
            new TriangleIndices(5, 11, 4),
            new TriangleIndices(11, 10, 2),
            new TriangleIndices(10, 7, 6),
            new TriangleIndices(7, 1, 8),

            new TriangleIndices(3, 9, 4),
            new TriangleIndices(3, 4, 2),
            new TriangleIndices(3, 2, 6),
            new TriangleIndices(3, 6, 8),
            new TriangleIndices(3, 8, 9),

            new TriangleIndices(4, 9, 5),
            new TriangleIndices(2, 4, 11),
            new TriangleIndices(6, 2, 10),
            new TriangleIndices(8, 6, 7),
            new TriangleIndices(9, 8, 1)
        };

        Dictionary<long, int> middlePointIndexCache = new Dictionary<long, int>();

        // Alt bölmeler
        for (int i = 0; i < subdivisions; i++)
        {
            List<TriangleIndices> faces2 = new List<TriangleIndices>();

            foreach (var tri in faces)
            {
                // 3 midpoint
                int a = GetMiddlePoint(tri.v1, tri.v2, ref vertices, ref middlePointIndexCache);
                int b = GetMiddlePoint(tri.v2, tri.v3, ref vertices, ref middlePointIndexCache);
                int c = GetMiddlePoint(tri.v3, tri.v1, ref vertices, ref middlePointIndexCache);

                // yeni 4 yüz
                faces2.Add(new TriangleIndices(tri.v1, a, c));
                faces2.Add(new TriangleIndices(tri.v2, b, a));
                faces2.Add(new TriangleIndices(tri.v3, c, b));
                faces2.Add(new TriangleIndices(a, b, c));
            }

            faces = faces2;
        }

        // Mesh'e aktar
        Vector3[] finalVertices = vertices.ToArray();
        int[] triangles = new int[faces.Count * 3];

        int triIndex = 0;
        foreach (var tri in faces)
        {
            triangles[triIndex++] = tri.v1;
            triangles[triIndex++] = tri.v2;
            triangles[triIndex++] = tri.v3;
        }

        mesh.vertices = finalVertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    // Golden ratio
    static float t = (1f + Mathf.Sqrt(5f)) / 2f;

    // Üçgen vertex ID'leri için struct
    struct TriangleIndices
    {
        public int v1, v2, v3;
        public TriangleIndices(int v1, int v2, int v3)
        {
            this.v1 = v1; this.v2 = v2; this.v3 = v3;
        }
    }

    // Orta noktaları cache ile hesapla
    static int GetMiddlePoint(int p1, int p2, ref List<Vector3> vertices, ref Dictionary<long, int> cache)
    {
        bool first = p1 < p2;
        long key = first ? ((long)p1 << 32) + p2 : ((long)p2 << 32) + p1;

        int ret;
        if (cache.TryGetValue(key, out ret))
            return ret;

        // orta nokta
        Vector3 middle = (vertices[p1] + vertices[p2]) * 0.5f;
        int index = vertices.Count;
        vertices.Add(middle.normalized);

        cache.Add(key, index);
        return index;
    }
}
