using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshCollider))]
[DisallowMultipleComponent]
public class TerrainWaterBarrier : MonoBehaviour
{
    [Header("Terrain & Threshold")]
    [Tooltip("Terrain to sample. Auto-finds Terrain on this object or Terrain.activeTerrain if left empty.")]
    public Terrain terrain;

    [Tooltip("Optional water plane/object. If assigned, uses its world Y position instead of Water Level Y.")]
    public Transform waterLevelReference;

    [Tooltip("World-space Y threshold below which terrain is treated as uncrossable water (used when Water Level Reference is empty).")]
    public float waterLevelY = -0.2f;

    [Tooltip("Shifts the effective threshold up (pushes wall slightly higher up the bank) or down (deeper into the water).")]
    public float heightOffset = 0f;

    [Header("Barrier Wall Geometry")]
    [Tooltip("How tall the invisible wall extends above the water threshold.")]
    [Min(0.5f)] public float wallHeightAboveWater = 5f;

    [Tooltip("How far the invisible wall extends below the water threshold.")]
    [Min(0.1f)] public float wallDepthBelowWater = 2f;

    [Tooltip("Heightmap stride. 1 = full terrain resolution (most accurate), 2+ = lighter mesh.")]
    [Min(1)] public int sampleStep = 1;

    [Tooltip("When false, wall faces point out of water onto land (so anything knocked into water can still exit). Enable to block both directions.")]
    public bool doubleSided = false;

    [Header("Optional Area Limit & Bridges")]
    [Tooltip("Only generate barriers inside the box below (useful on huge terrains).")]
    public bool limitToBounds = false;
    public Vector3 boundsCenter = Vector3.zero;
    public Vector3 boundsSize = new Vector3(200f, 50f, 200f);

    [Tooltip("Any wall segment whose midpoint falls inside one of these BoxColliders is omitted (use for bridges/crossings).")]
    public BoxCollider[] bridgeExclusions;

    [Header("Lifecycle & Preview")]
    [Tooltip("Automatically generates the collider mesh on Awake if no saved mesh is assigned.")]
    public bool rebuildOnAwake = true;

    public bool showDebugGizmos = true;
    public Color gizmoColor = new Color(0f, 0.85f, 1f, 0.7f);

    private MeshCollider meshCollider;
    private Mesh runtimeMesh;

    public int LastSegmentCount { get; private set; }
    public float EffectiveThresholdY =>
        (waterLevelReference != null ? waterLevelReference.position.y : waterLevelY) + heightOffset;

    private void Awake()
    {
        meshCollider = GetComponent<MeshCollider>();
        if (rebuildOnAwake && (meshCollider.sharedMesh == null || runtimeMesh != null))
        {
            RebuildBarrierMesh();
        }
    }

    private void OnDestroy()
    {
        if (runtimeMesh != null)
        {
            if (Application.isPlaying)
                Destroy(runtimeMesh);
            else
                DestroyImmediate(runtimeMesh);
            runtimeMesh = null;
        }
    }

    [ContextMenu("Rebuild Barrier Mesh")]
    public Mesh RebuildBarrierMesh()
    {
        if (meshCollider == null)
        {
            meshCollider = GetComponent<MeshCollider>();
        }

        if (terrain == null)
        {
            terrain = GetComponent<Terrain>();
            if (terrain == null)
            {
                terrain = Terrain.activeTerrain;
            }
        }

        if (terrain == null || terrain.terrainData == null)
        {
            Debug.LogWarning("[TerrainWaterBarrier] No Terrain or TerrainData assigned.", this);
            return null;
        }

        TerrainData data = terrain.terrainData;
        int res = data.heightmapResolution;
        Vector3 terrainPos = terrain.transform.position;
        Vector3 terrainSize = data.size;

        int step = Mathf.Max(1, sampleStep);
        float thresholdY = EffectiveThresholdY;

        int minX = 0;
        int maxX = res - 1;
        int minZ = 0;
        int maxZ = res - 1;

        if (limitToBounds)
        {
            Vector3 half = boundsSize * 0.5f;
            float normMinX = (boundsCenter.x - half.x - terrainPos.x) / terrainSize.x;
            float normMaxX = (boundsCenter.x + half.x - terrainPos.x) / terrainSize.x;
            float normMinZ = (boundsCenter.z - half.z - terrainPos.z) / terrainSize.z;
            float normMaxZ = (boundsCenter.z + half.z - terrainPos.z) / terrainSize.z;

            minX = Mathf.Clamp(Mathf.FloorToInt(normMinX * (res - 1)), 0, res - 1);
            maxX = Mathf.Clamp(Mathf.CeilToInt(normMaxX * (res - 1)), 0, res - 1);
            minZ = Mathf.Clamp(Mathf.FloorToInt(normMinZ * (res - 1)), 0, res - 1);
            maxZ = Mathf.Clamp(Mathf.CeilToInt(normMaxZ * (res - 1)), 0, res - 1);
        }

        int sampleWidth = maxX - minX + 1;
        int sampleHeight = maxZ - minZ + 1;
        if (sampleWidth < 2 || sampleHeight < 2)
        {
            Debug.LogWarning("[TerrainWaterBarrier] Sample bounds do not overlap the Terrain.", this);
            return null;
        }

        // Unity GetHeights returns float[z, x] normalized [0..1]
        float[,] heights = data.GetHeights(minX, minZ, sampleWidth, sampleHeight);

        float invResMinus1 = 1f / (res - 1);
        float bottomY = thresholdY - wallDepthBelowWater;
        float topY = thresholdY + wallHeightAboveWater;

        var vertices = new List<Vector3>(4096);
        var triangles = new List<int>(6144);
        int segmentCount = 0;

        for (int lz = 0; lz < sampleHeight - 1; lz += step)
        {
            int lzNext = Mathf.Min(lz + step, sampleHeight - 1);
            float z0 = terrainPos.z + (minZ + lz) * invResMinus1 * terrainSize.z;
            float z1 = terrainPos.z + (minZ + lzNext) * invResMinus1 * terrainSize.z;

            for (int lx = 0; lx < sampleWidth - 1; lx += step)
            {
                int lxNext = Mathf.Min(lx + step, sampleWidth - 1);
                float x0 = terrainPos.x + (minX + lx) * invResMinus1 * terrainSize.x;
                float x1 = terrainPos.x + (minX + lxNext) * invResMinus1 * terrainSize.x;

                float hBL = terrainPos.y + heights[lz, lx] * terrainSize.y;
                float hBR = terrainPos.y + heights[lz, lxNext] * terrainSize.y;
                float hTR = terrainPos.y + heights[lzNext, lxNext] * terrainSize.y;
                float hTL = terrainPos.y + heights[lzNext, lx] * terrainSize.y;

                // Bit = 1 means WATER (below threshold); Bit = 0 means LAND
                int mask = 0;
                if (hBL < thresholdY) mask |= 1;
                if (hBR < thresholdY) mask |= 2;
                if (hTR < thresholdY) mask |= 4;
                if (hTL < thresholdY) mask |= 8;

                if (mask == 0 || mask == 15) continue;

                // Edge crossing points in XZ (Edges: 0=Bottom, 1=Right, 2=Top, 3=Left)
                Vector2 e0 = new Vector2(Mathf.Lerp(x0, x1, SafeT(hBL, hBR, thresholdY)), z0);
                Vector2 e1 = new Vector2(x1, Mathf.Lerp(z0, z1, SafeT(hBR, hTR, thresholdY)));
                Vector2 e2 = new Vector2(Mathf.Lerp(x1, x0, SafeT(hTR, hTL, thresholdY)), z1);
                Vector2 e3 = new Vector2(x0, Mathf.Lerp(z1, z0, SafeT(hTL, hBL, thresholdY)));

                // Segments oriented so WATER is on the LEFT and LAND is on the RIGHT
                // => front-face normals point OUT of water toward land.
                switch (mask)
                {
                    case 1:  AddSegment(e0, e3, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 2:  AddSegment(e1, e0, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 3:  AddSegment(e1, e3, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 4:  AddSegment(e2, e1, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 6:  AddSegment(e2, e0, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 7:  AddSegment(e2, e3, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 8:  AddSegment(e3, e2, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 9:  AddSegment(e0, e2, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 11: AddSegment(e1, e2, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 12: AddSegment(e3, e1, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 13: AddSegment(e0, e1, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 14: AddSegment(e3, e0, bottomY, topY, vertices, triangles, ref segmentCount); break;
                    case 5:
                        if ((hBL + hBR + hTR + hTL) * 0.25f < thresholdY)
                        {
                            AddSegment(e0, e1, bottomY, topY, vertices, triangles, ref segmentCount);
                            AddSegment(e2, e3, bottomY, topY, vertices, triangles, ref segmentCount);
                        }
                        else
                        {
                            AddSegment(e0, e3, bottomY, topY, vertices, triangles, ref segmentCount);
                            AddSegment(e2, e1, bottomY, topY, vertices, triangles, ref segmentCount);
                        }
                        break;
                    case 10:
                        if ((hBL + hBR + hTR + hTL) * 0.25f < thresholdY)
                        {
                            AddSegment(e3, e0, bottomY, topY, vertices, triangles, ref segmentCount);
                            AddSegment(e1, e2, bottomY, topY, vertices, triangles, ref segmentCount);
                        }
                        else
                        {
                            AddSegment(e1, e0, bottomY, topY, vertices, triangles, ref segmentCount);
                            AddSegment(e3, e2, bottomY, topY, vertices, triangles, ref segmentCount);
                        }
                        break;
                }
            }
        }

        LastSegmentCount = segmentCount;

        if (runtimeMesh != null)
        {
            if (Application.isPlaying)
                Destroy(runtimeMesh);
            else
                DestroyImmediate(runtimeMesh);
        }

        if (vertices.Count == 0)
        {
            meshCollider.sharedMesh = null;
            runtimeMesh = null;
            return null;
        }

        Mesh mesh = new Mesh
        {
            name = $"{gameObject.name}_WaterBarrierMesh",
            indexFormat = IndexFormat.UInt32
        };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        runtimeMesh = mesh;
        meshCollider.convex = false;
        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = mesh;

        return mesh;
    }

    public void AssignSavedMesh(Mesh savedAsset)
    {
        if (meshCollider == null)
        {
            meshCollider = GetComponent<MeshCollider>();
        }

        if (runtimeMesh != null && runtimeMesh != savedAsset)
        {
            if (Application.isPlaying)
                Destroy(runtimeMesh);
            else
                DestroyImmediate(runtimeMesh);
        }

        runtimeMesh = null;
        meshCollider.convex = false;
        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = savedAsset;
    }

    [ContextMenu("Clear Barrier Mesh")]
    public void ClearBarrierMesh()
    {
        if (meshCollider == null)
        {
            meshCollider = GetComponent<MeshCollider>();
        }

        meshCollider.sharedMesh = null;
        LastSegmentCount = 0;

        if (runtimeMesh != null)
        {
            if (Application.isPlaying)
                Destroy(runtimeMesh);
            else
                DestroyImmediate(runtimeMesh);
            runtimeMesh = null;
        }
    }

    private void AddSegment(
        Vector2 a,
        Vector2 b,
        float bottomY,
        float topY,
        List<Vector3> vertices,
        List<int> triangles,
        ref int segmentCount)
    {
        if ((b - a).sqrMagnitude < 1e-6f) return;

        if (bridgeExclusions != null && bridgeExclusions.Length > 0)
        {
            Vector3 midWorld = new Vector3((a.x + b.x) * 0.5f, (bottomY + topY) * 0.5f, (a.y + b.y) * 0.5f);
            if (IsInsideAnyExclusion(midWorld)) return;
        }

        int baseIndex = vertices.Count;

        // Convert world coordinates to this GameObject's local space so the collider stays aligned anywhere
        vertices.Add(transform.InverseTransformPoint(new Vector3(a.x, bottomY, a.y)));
        vertices.Add(transform.InverseTransformPoint(new Vector3(a.x, topY, a.y)));
        vertices.Add(transform.InverseTransformPoint(new Vector3(b.x, topY, b.y)));
        vertices.Add(transform.InverseTransformPoint(new Vector3(b.x, bottomY, b.y)));

        // Front face (normal points right of A->B, i.e. out of water toward land)
        triangles.Add(baseIndex + 0);
        triangles.Add(baseIndex + 1);
        triangles.Add(baseIndex + 2);

        triangles.Add(baseIndex + 0);
        triangles.Add(baseIndex + 2);
        triangles.Add(baseIndex + 3);

        if (doubleSided)
        {
            triangles.Add(baseIndex + 0);
            triangles.Add(baseIndex + 2);
            triangles.Add(baseIndex + 1);

            triangles.Add(baseIndex + 0);
            triangles.Add(baseIndex + 3);
            triangles.Add(baseIndex + 2);
        }

        segmentCount++;
    }

    private bool IsInsideAnyExclusion(Vector3 worldPoint)
    {
        for (int i = 0; i < bridgeExclusions.Length; i++)
        {
            BoxCollider box = bridgeExclusions[i];
            if (box == null) continue;

            Vector3 local = box.transform.InverseTransformPoint(worldPoint) - box.center;
            Vector3 half = box.size * 0.5f;
            if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z)
            {
                return true;
            }
        }
        return false;
    }

    private static float SafeT(float h0, float h1, float threshold)
    {
        float denom = h1 - h0;
        if (Mathf.Abs(denom) < 1e-6f) return 0.5f;
        return Mathf.Clamp01((threshold - h0) / denom);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;

        if (limitToBounds)
        {
            Gizmos.color = new Color(1f, 0.85f, 0f, 0.5f);
            Gizmos.DrawWireCube(boundsCenter, boundsSize);
        }

        if (meshCollider == null)
        {
            meshCollider = GetComponent<MeshCollider>();
        }

        if (meshCollider != null && meshCollider.sharedMesh != null)
        {
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireMesh(meshCollider.sharedMesh, transform.position, transform.rotation, transform.lossyScale);
        }
    }
}
