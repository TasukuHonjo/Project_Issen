using UnityEngine;

public static class QuadMeshBuilder
{
    public static GameObject Create(
        string name,
        Vector2[] vertices,
        Material material)
    {
        GameObject go = new(name);

        Mesh mesh = new Mesh();

        Vector3[] v = new Vector3[vertices.Length];

        for (int i = 0; i < vertices.Length; i++)
            v[i] = vertices[i];

        mesh.vertices = v;

        mesh.triangles = new int[]
        {
            0,1,2,
            0,2,3
        };

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        go.AddComponent<MeshFilter>().mesh = mesh;
        go.AddComponent<MeshRenderer>().material = material;

        return go;
    }
}