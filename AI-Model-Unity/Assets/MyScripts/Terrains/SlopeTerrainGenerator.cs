using UnityEngine;

[RequireComponent(typeof(MeshFilter))]      // 필요한 컴포넌트 자동 추가
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class SlopeTerrainGenerator : MonoBehaviour
{
    [Header("Initialization Settings")]
    public bool generateOnAwake = true; // 스스로 지형 생성 여부

    [Header("Terrain Settings")]

    [Min(0.1f)]
    public float width = 20f;

    [Min(0.1f)]
    public float slopeLength = 20f; // 한 쪽 경사면 길이

    [Range(1f, 60f)]
    public float slopeAngle = 15f; // 경사면 각도

    private Mesh m_Mesh;

    private void Awake()
    {
        if (generateOnAwake)
        {
            GenerateTerrain();
        }
    }
   
    public void GenerateTerrain()
    {
        float angle = slopeAngle * Mathf.Deg2Rad;

        float halfWidth = width * 0.5f;
        float halfLength = slopeLength * Mathf.Cos(angle);
        float height = slopeLength * Mathf.Sin(angle);

        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-halfWidth, 0f, -halfLength),
            new Vector3(-halfWidth, height, 0f),
            new Vector3(-halfWidth, 0f, halfLength),

            new Vector3(halfWidth, 0f, -halfLength),
            new Vector3(halfWidth, height, 0f),
            new Vector3(halfWidth, 0f, halfLength)
        };

        int[] triangles = new int[]
        {
            // Left
            0, 2, 1,

            // Right
            3, 4, 5,

            // First slope
            0, 1, 4,
            0, 4, 3,

            // Second slope
            1, 2, 5,
            1, 5, 4,

            // Bottom
            0, 3, 5,
            0, 5, 2
        };

        if (m_Mesh == null)
        {
            m_Mesh = new Mesh();
            m_Mesh.name = "SlopeTerrainMesh";
        }
        else
        {
            m_Mesh.Clear();
        }

        Vector3[] flatVertices = new Vector3[triangles.Length];
        int[] flatTriangles = new int[triangles.Length];

        for (int i = 0; i < triangles.Length; i++)
        {
            flatVertices[i] = vertices[triangles[i]];
            flatTriangles[i] = i;
        }

        m_Mesh.vertices = flatVertices;
        m_Mesh.triangles = flatTriangles;

        m_Mesh.RecalculateNormals();
        m_Mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = m_Mesh;

        MeshCollider meshCollider = GetComponent<MeshCollider>();

        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = m_Mesh;
    }

    private void OnDestroy()
    {
        if (m_Mesh != null)
            Destroy(m_Mesh);
    }
}