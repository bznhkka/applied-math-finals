
using UnityEngine;
using System.Collections.Generic;

public class BoxRender3D : MonoBehaviour, IBoxVolume
{
    #region Variables

    [SerializeField] public Material lineMaterial;

    [Header("Box Dimensions (world units)")]
    [SerializeField, Min(0.01f)]
    private Vector3 size = Vector3.one;

    [Header("Offset from transform position (optional)")]
    [SerializeField]
    private Vector3 localOffset = Vector3.zero;

    // IBoxVolume interface properties
    public Vector3 Size => size;
    public Vector3 LocalOffset => localOffset;

    private Mesh mesh;
    private Material material;
    private RenderParams renderParams;
    private readonly List<Matrix4x4> matrices = new();

    private Vector3 lastSize;
    private bool meshDirty = true;

    #endregion

    void Start()
    {
        if (lineMaterial == null)
        {
            Debug.LogError(
                $"{nameof(BoxRender3D)}: assign a material in the Inspector.",
                this
            );

            enabled = false;
            return;
        }

        material = new Material(lineMaterial)
        {
            enableInstancing = true
        };

        renderParams = new RenderParams(material);

        RebuildMeshIfNeeded();

        matrices.Add(CurrentMatrix());
    }

    // Rebuilds the mesh when its dimensions change.
    void RebuildMeshIfNeeded()
    {
        if (!meshDirty && lastSize == size)
            return;

        if (mesh == null)
            mesh = new Mesh { name = "Box" };

        var vertices = new List<Vector3>(24);
        var triangles = new List<int>(36);
        var uvs = new List<Vector2>(24);
        var normals = new List<Vector3>(24);

        Vector3 half = size * 0.5f;

        AddFace(Vector3.forward, Vector3.up, half,
            vertices, triangles, uvs, normals);

        AddFace(Vector3.back, Vector3.up, half,
            vertices, triangles, uvs, normals);

        AddFace(Vector3.up, Vector3.forward, half,
            vertices, triangles, uvs, normals);

        AddFace(Vector3.down, Vector3.forward, half,
            vertices, triangles, uvs, normals);

        AddFace(Vector3.right, Vector3.up, half,
            vertices, triangles, uvs, normals);

        AddFace(Vector3.left, Vector3.up, half,
            vertices, triangles, uvs, normals);

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(normals);
        mesh.RecalculateBounds();

        lastSize = size;
        meshDirty = false;
    }

    void AddFace(
        Vector3 normal,
        Vector3 up,
        Vector3 half,
        List<Vector3> vertices,
        List<int> triangles,
        List<Vector2> uvs,
        List<Vector3> normals
    )
    {
        Vector3 right = Vector3.Cross(up, -normal);

        Vector3 center = Vector3.Scale(normal, half);
        Vector3 r = Vector3.Scale(right, half);
        Vector3 u = Vector3.Scale(up, half);

        int vertCount = vertices.Count;

        vertices.Add(center - r - u);
        vertices.Add(center + r - u);
        vertices.Add(center + r + u);
        vertices.Add(center - r + u);

        triangles.Add(vertCount + 0);
        triangles.Add(vertCount + 3);
        triangles.Add(vertCount + 2);

        triangles.Add(vertCount + 2);
        triangles.Add(vertCount + 1);
        triangles.Add(vertCount + 0);

        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(1, 0));
        uvs.Add(new Vector2(1, 1));
        uvs.Add(new Vector2(0, 1));

        for (int i = 0; i < 4; i++)
            normals.Add(normal);
    }

    Matrix4x4 CurrentMatrix()
    {
        return Matrix4x4.TRS(
            transform.position + localOffset,
            transform.rotation,
            Vector3.one
        );
    }

    void LateUpdate()
    {
        if (size != lastSize)
            meshDirty = true;

        RebuildMeshIfNeeded();

        if (mesh == null || matrices.Count == 0)
            return;

        matrices[0] = CurrentMatrix();

        int count = Mathf.Min(matrices.Count, 511);

        Graphics.RenderMeshInstanced(
            renderParams,
            mesh,
            0,
            matrices,
            count
        );
    }

    void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);

        if (material != null)
            Destroy(material);
    }
}
