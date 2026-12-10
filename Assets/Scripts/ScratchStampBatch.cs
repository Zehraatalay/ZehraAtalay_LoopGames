using System.Collections.Generic;
using UnityEngine;

internal sealed class ScratchStampBatch
{
    private const int MaxVertexCount = 65532;

    private readonly List<Vector3> vertices = new List<Vector3>(256);
    private readonly List<Vector2> uv = new List<Vector2>(256);
    private readonly List<Color32> colors = new List<Color32>(256);
    private readonly List<int> indices = new List<int>(384);

    public bool IsEmpty => vertices.Count == 0;

    public void Add(Rect area, Vector2 position, Vector2 halfBrush)
    {
        if (vertices.Count >= MaxVertexCount)
            return;

        Vector2 center = new Vector2(
            (position.x - area.xMin) / area.width,
            (position.y - area.yMin) / area.height);

        Vector2 min = center - halfBrush;
        Vector2 max = center + halfBrush;

        if (max.x <= 0f || max.y <= 0f || min.x >= 1f || min.y >= 1f)
            return;

        int start = vertices.Count;
        vertices.Add(new Vector3(min.x, max.y, 0f));
        vertices.Add(new Vector3(max.x, max.y, 0f));
        vertices.Add(new Vector3(max.x, min.y, 0f));
        vertices.Add(new Vector3(min.x, min.y, 0f));

        uv.Add(Vector2.up);
        uv.Add(Vector2.one);
        uv.Add(Vector2.right);
        uv.Add(Vector2.zero);

        for (int i = 0; i < 4; i++)
            colors.Add(new Color32(255, 255, 255, 255));

        indices.Add(start);
        indices.Add(start + 1);
        indices.Add(start + 2);
        indices.Add(start + 2);
        indices.Add(start + 3);
        indices.Add(start);
    }

    public void WriteTo(Mesh mesh, Vector2 halfBrush)
    {
        mesh.Clear(false);
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0, false);

        mesh.bounds = new Bounds(
            new Vector3(0.5f, 0.5f, 0f),
            new Vector3(1f + 4f * halfBrush.x, 1f + 4f * halfBrush.y, 1f));
    }

    public void Clear()
    {
        vertices.Clear();
        uv.Clear();
        colors.Clear();
        indices.Clear();
    }
}