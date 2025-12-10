using UnityEngine;
using System.Collections.Generic;

public class TerrainFace_Icosphere
{
   
    int subdivisions;

    List<Vector3> verts;
    List<int> tris;

    Dictionary<long, int> midCache;

    public TerrainFace_Icosphere( int subdivisions)
    {
        
        this.subdivisions = subdivisions;
    }

    public Mesh BuildIcosphereMesh()
    {
        verts = new List<Vector3>();
        tris = new List<int>();
        midCache = new Dictionary<long, int>();

        CreateIcosahedron();
        SubdivideIcosahedron(subdivisions);
        

        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();

        return mesh;
    }

    // -----------------------------------
    // ICO BASE
    // -----------------------------------
    void CreateIcosahedron()
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;

        AddVert(new Vector3(-1,  t, 0));
        AddVert(new Vector3( 1,  t, 0));
        AddVert(new Vector3(-1, -t, 0));
        AddVert(new Vector3( 1, -t, 0));

        AddVert(new Vector3(0, -1,  t));
        AddVert(new Vector3(0,  1,  t));
        AddVert(new Vector3(0, -1, -t));
        AddVert(new Vector3(0,  1, -t));

        AddVert(new Vector3( t, 0, -1));
        AddVert(new Vector3( t, 0,  1));
        AddVert(new Vector3(-t, 0, -1));
        AddVert(new Vector3(-t, 0,  1));

        int[] baseTris =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        tris.AddRange(baseTris);
    }

    // -----------------------------------
    // SUBDIVISION
    // -----------------------------------
    void SubdivideIcosahedron(int iterations)
    {
        for (int i = 0; i < iterations; i++)
        {
            List<int> newTris = new List<int>();

            for (int t = 0; t < tris.Count; t += 3)
            {
                int v1 = tris[t];
                int v2 = tris[t + 1];
                int v3 = tris[t + 2];

                int a = MidPoint(v1, v2);
                int b = MidPoint(v2, v3);
                int c = MidPoint(v3, v1);

                newTris.Add(v1); newTris.Add(a); newTris.Add(c);
                newTris.Add(v2); newTris.Add(b); newTris.Add(a);
                newTris.Add(v3); newTris.Add(c); newTris.Add(b);
                newTris.Add(a);  newTris.Add(b); newTris.Add(c);
            }

            tris = newTris;
        }
    }

    // -----------------------------------
    // MIDDLE POINT CACHE
    // -----------------------------------
    int MidPoint(int i1, int i2)
    {
        long key = i1 < i2 ? ((long)i1 << 32) + i2 : ((long)i2 << 32) + i1;

        if (midCache.TryGetValue(key, out int idx))
            return idx;

        Vector3 middle = (verts[i1] + verts[i2]) * 0.5f;
        int newIndex = AddVert(middle);
        midCache[key] = newIndex;

        return newIndex;
    }

    int AddVert(Vector3 v)
    {
        verts.Add(v.normalized);
        return verts.Count - 1;
    }

    // -----------------------------------
    // APPLY SHAPE (NOISE + RADIUS)
    // -----------------------------------
    
}
