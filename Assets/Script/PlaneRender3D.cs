using UnityEngine;
using System.Collections.Generic;

public class PlaneRender3D : MonoBehaviour, IBoxVolume
{
    #region Variables
    [SerializeField] public Material planeMaterial;

    [Header("Plane Dimensions (world units)")]
    [SerializeField, Min(0.01f)] private float width = 4f;
    [SerializeField, Min(0.01f)] private float depth = 4f;
    [Tooltip("Visual thickness of the slab. Collision uses this too, so keep it small but non-zero.")]
    [SerializeField, Min(0.01f)] private float thickness = 0.1f;

    [Header("Offset from transform position (optional)")]
    [SerializeField] private Vector3 localOffset = Vector3.zero;

    public Vector3 Size => new Vector3(width, thickness, depth);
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
        if (planeMaterial == null)
        {
            Debug.LogError($"{nameof(PlaneRender3D)}: assign a material in the Inspector.", this);
            enabled = false;
            return;
        }

        material = new Material(planeMaterial) { enableInstancing = true };
        renderParams = new RenderParams(material);

        RebuildMeshIfNeeded();
        matrices.Add(CurrentMatrix());
    }

    void RebuildMeshIfNeeded()
    {
        Vector3 size = Size;
        if (!meshDirty && lastSize == size) return;

        if (mesh == null) mesh = new Mesh { name = "Plane" };

        var vertices  = new List<Vector3>(8);
        var triangles = new List<int>(12);
        var uvs       = new List<Vector2>(8);
        var normals   = new List<Vector3>(8);

        Vector3 half = size * 0.5f;

        // Top and bottom faces only — a plane/slab. The top face is what
        // the player sees and lands on; the bottom keeps it visible from below.
        AddFace(Vector3.up,   Vector3.forward, half, vertices, triangles, uvs, normals);
        AddFace(Vector3.down, Vector3.forward, half, vertices, triangles, uvs, normals);

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(normals);
        mesh.RecalculateBounds();

        lastSize = size;
        meshDirty = false;
    }

    void AddFace(Vector3 normal, Vector3 up, Vector3 half,
                 List<Vector3> vertices, List<int> triangles,
                 List<Vector2> uvs, List<Vector3> normals)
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
        return Matrix4x4.TRS(transform.position + localOffset, transform.rotation, Vector3.one);
    }

    void LateUpdate()
    {
        if (Size != lastSize)
            meshDirty = true;

        RebuildMeshIfNeeded();

        matrices[0] = CurrentMatrix();
        int count = Mathf.Min(matrices.Count, 511);
        Graphics.RenderMeshInstanced(renderParams, mesh, 0, matrices, count);
    }

    void OnDestroy()
    {
        Destroy(mesh);
        Destroy(material);
    }
}