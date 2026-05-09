using System.Collections.Generic;
using UnityEngine;

public class MeshData
{
    public List<Vector3> vertices = new List<Vector3>();
    public List<int> triangles = new List<int>();
    public List<Vector2> uvs = new List<Vector2>();
    public List<Color> colors = new List<Color>();

    public List<Vector3> colliderVertices = new List<Vector3>();
    public List<int> colliderTriangles = new List<int>();

    public MeshData waterMesh;
    private bool isMainMesh = true;

    public MeshData(bool isMainMesh)
    {
        if (isMainMesh)
        {
            waterMesh = new MeshData(false);
        }
    }

    public void AddVertex(Vector3 vertex, bool vertexGenerateCollider)
    {
        vertices.Add(vertex);
        if (vertexGenerateCollider)
        {
            colliderVertices.Add(vertex);
        }
    }

    public void AddQuadTriangles(bool quadGenerateCollider)
    {
        triangles.Add(vertices.Count - 4);
        triangles.Add(vertices.Count - 3);
        triangles.Add(vertices.Count - 2);

        triangles.Add(vertices.Count - 4);
        triangles.Add(vertices.Count - 2);
        triangles.Add(vertices.Count - 1);

        if (quadGenerateCollider)
        {
            colliderTriangles.Add(vertices.Count - 4);
            colliderTriangles.Add(vertices.Count - 3);
            colliderTriangles.Add(vertices.Count - 2);
            colliderTriangles.Add(vertices.Count - 4);
            colliderTriangles.Add(vertices.Count - 2);
            colliderTriangles.Add(vertices.Count - 1);
        }
    }

    public void AddQuadColors(Color color)
    {
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
    }
}
