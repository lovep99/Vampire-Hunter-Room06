using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// One static mesh per architectural group, with faces batched by the shared chapel materials.
internal sealed class Room06WorldMesh
{
    internal Matrix4x4 Frame = Matrix4x4.identity;
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly Dictionary<Material, List<int>> faces = new Dictionary<Material, List<int>>();

    internal void FrameAt(Vector3 position, float heading = 0)
    {
        Frame = Matrix4x4.TRS(position, Quaternion.Euler(0, heading, 0), Vector3.one);
    }

    void Vertex(Vector3 p, Vector3 normal)
    {
        vertices.Add(Frame.MultiplyPoint3x4(p));
        if (Mathf.Abs(normal.y) > 0.6f) uvs.Add(new Vector2(p.x, p.z));
        else if (Mathf.Abs(normal.x) > 0.6f) uvs.Add(new Vector2(p.z, p.y));
        else uvs.Add(new Vector2(p.x, p.y));
    }

    List<int> Face(Material material)
    {
        if (!faces.TryGetValue(material, out var indices))
        {
            indices = new List<int>();
            faces.Add(material, indices);
        }
        return indices;
    }

    internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material mat, Vector3 outward)
    {
        var normal = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(normal, outward) < 0) { var temp = b; b = d; d = temp; normal = -normal; }
        int i = vertices.Count;
        Vertex(a, normal); Vertex(b, normal); Vertex(c, normal); Vertex(d, normal);
        var indices = Face(mat);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        indices.Add(i); indices.Add(i+2); indices.Add(i+3);
    }

    internal void Tri(Vector3 a, Vector3 b, Vector3 c, Material mat, Vector3 outward)
    {
        var normal = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(normal, outward) < 0) { var temp = b; b = c; c = temp; normal = -normal; }
        int i = vertices.Count;
        Vertex(a, normal); Vertex(b, normal); Vertex(c, normal);
        var indices = Face(mat);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
    }

    // Extrude a four-sided profile in the XY plane, centered on z.
    internal void CarvedBlock(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float z, float depth, Material mat)
    {
        var v0 = new Vector3(a.x, a.y, z-depth/2);
        var v1 = new Vector3(b.x, b.y, z-depth/2);
        var v2 = new Vector3(c.x, c.y, z-depth/2);
        var v3 = new Vector3(d.x, d.y, z-depth/2);
        var dz = Vector3.forward * depth;
        var center = (v0+v1+v2+v3)*.25f;
        Quad(v0,v1,v2,v3,mat,Vector3.back);
        Quad(v0+dz,v1+dz,v2+dz,v3+dz,mat,Vector3.forward);
        Quad(v0,v1,v1+dz,v0+dz,mat,(v0+v1)*.5f-center);
        Quad(v1,v2,v2+dz,v1+dz,mat,(v1+v2)*.5f-center);
        Quad(v2,v3,v3+dz,v2+dz,mat,(v2+v3)*.5f-center);
        Quad(v3,v0,v0+dz,v3+dz,mat,(v3+v0)*.5f-center);
    }

    internal void Block(float x, float y, float z, float width, float height, float depth, Material mat)
    {
        float l = x-width/2, r = x+width/2, b = y-height/2, t = y+height/2;
        CarvedBlock(new Vector2(l,b),new Vector2(r,b),new Vector2(r,t),new Vector2(l,t),z,depth,mat);
    }

    internal void Column(Vector3 origin, float bottom, float top, float height, int sides, Material mat)
    {
        for (int i = 0; i < sides; ++i)
        {
            float a = 2*Mathf.PI*i/sides, b = 2*Mathf.PI*(i+1)/sides;
            var first = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var second = new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
            var up = Vector3.up * height;
            Quad(origin+first*bottom,origin+second*bottom,origin+up+second*top,origin+up+first*top,
                 mat,first+second);
            Tri(origin+up, origin+up+first*top, origin+up+second*top, mat, Vector3.up);
            Tri(origin, origin+first*bottom, origin+second*bottom, mat, Vector3.down);
        }
    }

    internal void Rod(Vector3 from, Vector3 to, float radius, Material mat, int sides = 6)
    {
        var delta = to-from;
        if (delta.sqrMagnitude < .000001f) return;
        var saved = Frame;
        Frame *= Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, delta.normalized), Vector3.one);
        Column(Vector3.zero, radius, radius, delta.magnitude, sides, mat);
        Frame = saved;
    }

    internal Mesh Finish(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = faces.Count;
        var materials = new List<Material>();
        foreach (var pair in faces)
        {
            mesh.SetTriangles(pair.Value, materials.Count);
            materials.Add(pair.Key);
        }
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
        return mesh;
    }
}
