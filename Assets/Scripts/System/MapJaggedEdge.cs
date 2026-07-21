using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public class MapJaggedEdge : MonoBehaviour
{
    private const string GeneratedPrefix = "__GeneratedJaggedEdge_";

    [Header("Bounds Source")]
    [SerializeField] private MapBounds mapBounds;
    [SerializeField] private SpriteRenderer mapRenderer;

    [Header("Shape")]
    [SerializeField] private float outsideDepth = 3f;
    [SerializeField] private float jaggedInset = 0.45f;
    [SerializeField] private float toothWidth = 0.28f;
    [SerializeField] private float minInsetRatio = 0.25f;
    [SerializeField] private int seed = 37;

    [Header("Sides")]
    [SerializeField] private bool drawTop = true;
    [SerializeField] private bool drawBottom = true;
    [SerializeField] private bool drawLeft = true;
    [SerializeField] private bool drawRight = true;

    [Header("Rendering")]
    [SerializeField] private Color edgeColor = Color.black;
    [SerializeField] private Material edgeMaterial;
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = 5;
    [SerializeField] private float localZOffset = 0f;

    private readonly List<Vector3> vertices = new List<Vector3>(128);
    private readonly List<int> triangles = new List<int>(256);
    private Material runtimeMaterial;
    private bool rebuildQueued;

    private void OnEnable()
    {
        Rebuild();
    }

    private void OnDisable()
    {
        ClearGeneratedEdges();
        DestroyRuntimeMaterial();
    }

    private void Reset()
    {
        mapBounds = GetComponent<MapBounds>();
        mapRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnValidate()
    {
        outsideDepth = Mathf.Max(0.01f, outsideDepth);
        jaggedInset = Mathf.Max(0.01f, jaggedInset);
        toothWidth = Mathf.Max(0.05f, toothWidth);
        minInsetRatio = Mathf.Clamp01(minInsetRatio);

        if (isActiveAndEnabled)
        {
            QueueRebuild();
        }
    }

    private void QueueRebuild()
    {
        if (Application.isPlaying)
        {
            Rebuild();
            return;
        }

#if UNITY_EDITOR
        if (rebuildQueued) return;

        rebuildQueued = true;
        UnityEditor.EditorApplication.delayCall += DelayedEditorRebuild;
#else
        Rebuild();
#endif
    }

#if UNITY_EDITOR
    private void DelayedEditorRebuild()
    {
        rebuildQueued = false;
        if (this == null || !isActiveAndEnabled) return;

        Rebuild();
    }
#endif

    [ContextMenu("Rebuild Jagged Edge")]
    public void Rebuild()
    {
        if (!TryGetWorldBounds(out Rect boundsRect)) return;

        ClearGeneratedEdges();
        Material material = ResolveMaterial();

        if (drawTop)
        {
            CreateHorizontalEdge("Top", boundsRect, true, material);
        }

        if (drawBottom)
        {
            CreateHorizontalEdge("Bottom", boundsRect, false, material);
        }

        if (drawLeft)
        {
            CreateVerticalEdge("Left", boundsRect, false, material);
        }

        if (drawRight)
        {
            CreateVerticalEdge("Right", boundsRect, true, material);
        }
    }

    private bool TryGetWorldBounds(out Rect boundsRect)
    {
        if (mapBounds == null)
        {
            mapBounds = GetComponent<MapBounds>();
        }

        if (mapBounds != null)
        {
            boundsRect = mapBounds.GetBoundsRect();
            return boundsRect.width > 0f && boundsRect.height > 0f;
        }

        if (mapRenderer == null)
        {
            mapRenderer = GetComponent<SpriteRenderer>();
        }

        if (mapRenderer != null)
        {
            Bounds bounds = mapRenderer.bounds;
            boundsRect = Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
            return boundsRect.width > 0f && boundsRect.height > 0f;
        }

        boundsRect = default;
        return false;
    }

    private void CreateHorizontalEdge(string edgeName, Rect rect, bool top, Material material)
    {
        float xMin = rect.xMin - outsideDepth;
        float xMax = rect.xMax + outsideDepth;
        float length = xMax - xMin;
        int pointCount = Mathf.Max(2, Mathf.CeilToInt(length / toothWidth) + 1);
        float outerY = top ? rect.yMax + outsideDepth : rect.yMin - outsideDepth;

        vertices.Clear();
        triangles.Clear();

        for (int i = 0; i < pointCount; i++)
        {
            float t = pointCount == 1 ? 0f : i / (float)(pointCount - 1);
            float x = Mathf.Lerp(xMin, xMax, t);
            float inset = GetInset(i, top ? 0 : 1);
            float innerY = top ? rect.yMax - inset : rect.yMin + inset;

            vertices.Add(ToLocalPoint(new Vector3(x, outerY, 0f)));
            vertices.Add(ToLocalPoint(new Vector3(x, innerY, 0f)));
        }

        AddStripTriangles(pointCount);
        CreateEdgeObject(edgeName, material);
    }

    private void CreateVerticalEdge(string edgeName, Rect rect, bool right, Material material)
    {
        float yMin = rect.yMin - outsideDepth;
        float yMax = rect.yMax + outsideDepth;
        float length = yMax - yMin;
        int pointCount = Mathf.Max(2, Mathf.CeilToInt(length / toothWidth) + 1);
        float outerX = right ? rect.xMax + outsideDepth : rect.xMin - outsideDepth;

        vertices.Clear();
        triangles.Clear();

        for (int i = 0; i < pointCount; i++)
        {
            float t = pointCount == 1 ? 0f : i / (float)(pointCount - 1);
            float y = Mathf.Lerp(yMin, yMax, t);
            float inset = GetInset(i, right ? 2 : 3);
            float innerX = right ? rect.xMax - inset : rect.xMin + inset;

            vertices.Add(ToLocalPoint(new Vector3(outerX, y, 0f)));
            vertices.Add(ToLocalPoint(new Vector3(innerX, y, 0f)));
        }

        AddStripTriangles(pointCount);
        CreateEdgeObject(edgeName, material);
    }

    private float GetInset(int pointIndex, int sideOffset)
    {
        float noise = Hash01(seed + sideOffset * 1009 + pointIndex * 9176);
        float ratio = Mathf.Lerp(minInsetRatio, 1f, noise);
        return jaggedInset * ratio;
    }

    private static float Hash01(int value)
    {
        unchecked
        {
            uint x = (uint)value;
            x ^= x >> 16;
            x *= 0x7feb352d;
            x ^= x >> 15;
            x *= 0x846ca68b;
            x ^= x >> 16;
            return (x & 0x00ffffff) / 16777215f;
        }
    }

    private Vector3 ToLocalPoint(Vector3 worldPoint)
    {
        Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
        localPoint.z += localZOffset;
        return localPoint;
    }

    private void AddStripTriangles(int pointCount)
    {
        for (int i = 0; i < pointCount - 1; i++)
        {
            int start = i * 2;
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);

            triangles.Add(start + 2);
            triangles.Add(start + 1);
            triangles.Add(start + 3);
        }
    }

    private void CreateEdgeObject(string edgeName, Material material)
    {
        GameObject edgeObject = new GameObject(GeneratedPrefix + edgeName);
        edgeObject.hideFlags = HideFlags.HideAndDontSave;
        edgeObject.transform.SetParent(transform, false);

        Mesh mesh = new Mesh
        {
            name = GeneratedPrefix + edgeName + "_Mesh",
            hideFlags = HideFlags.HideAndDontSave
        };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        MeshFilter meshFilter = edgeObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = mesh;

        MeshRenderer meshRenderer = edgeObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.sortingLayerName = sortingLayerName;
        meshRenderer.sortingOrder = sortingOrder;
    }

    private Material ResolveMaterial()
    {
        Material material = edgeMaterial != null ? edgeMaterial : GetRuntimeMaterial();
        ApplyMaterialColor(material);
        return material;
    }

    private Material GetRuntimeMaterial()
    {
        if (runtimeMaterial != null) return runtimeMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        runtimeMaterial = new Material(shader)
        {
            name = "Runtime Jagged Edge Material",
            hideFlags = HideFlags.HideAndDontSave
        };
        return runtimeMaterial;
    }

    private void ApplyMaterialColor(Material material)
    {
        if (material == null) return;

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", edgeColor);
        }
        else if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", edgeColor);
        }
    }

    private void ClearGeneratedEdges()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (!child.name.StartsWith(GeneratedPrefix)) continue;

            MeshFilter meshFilter = child.GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                DestroyObject(meshFilter.sharedMesh);
            }

            DestroyObject(child.gameObject);
        }
    }

    private void DestroyRuntimeMaterial()
    {
        if (runtimeMaterial == null) return;

        DestroyObject(runtimeMaterial);
        runtimeMaterial = null;
    }

    private static void DestroyObject(Object target)
    {
        if (target == null) return;

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }
}
