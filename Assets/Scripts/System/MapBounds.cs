using UnityEngine;

[DisallowMultipleComponent]
public class MapBounds : MonoBehaviour
{
    [SerializeField] private SpriteRenderer mapRenderer;
    [SerializeField] private bool useRendererBounds = true;
    [SerializeField] private Vector2 fallbackMin = new Vector2(-10f, -10f);
    [SerializeField] private Vector2 fallbackMax = new Vector2(10f, 10f);

    public static MapBounds Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("MapBounds scene has multiple instances; using the latest active instance.");
        }

        Instance = this;

        if (mapRenderer == null)
        {
            mapRenderer = GetComponent<SpriteRenderer>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Reset()
    {
        mapRenderer = GetComponent<SpriteRenderer>();
    }

    public Rect GetBoundsRect()
    {
        if (useRendererBounds && mapRenderer != null)
        {
            Bounds bounds = mapRenderer.bounds;
            return Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
        }

        return Rect.MinMaxRect(
            Mathf.Min(fallbackMin.x, fallbackMax.x),
            Mathf.Min(fallbackMin.y, fallbackMax.y),
            Mathf.Max(fallbackMin.x, fallbackMax.x),
            Mathf.Max(fallbackMin.y, fallbackMax.y)
        );
    }

    public Vector2 ClampPosition(Vector2 position, float margin = 0f)
    {
        return ClampToRect(position, GetBoundsRect(), margin);
    }

    public Vector2 ClampPosition(Vector2 position, Vector2 minOffset, Vector2 maxOffset)
    {
        return ClampToRect(position, GetBoundsRect(), minOffset, maxOffset);
    }

    public Vector3 ClampPosition(Vector3 position, float margin = 0f)
    {
        Vector2 clamped = ClampPosition((Vector2)position, margin);
        return new Vector3(clamped.x, clamped.y, position.z);
    }

    public Vector3 ClampPosition(Vector3 position, Vector2 minOffset, Vector2 maxOffset)
    {
        Vector2 clamped = ClampPosition((Vector2)position, minOffset, maxOffset);
        return new Vector3(clamped.x, clamped.y, position.z);
    }

    public Vector2 GetRandomPosition(float margin = 0f)
    {
        Rect rect = ApplyMargin(GetBoundsRect(), margin);
        if (rect.width <= 0f || rect.height <= 0f)
        {
            return rect.center;
        }

        return new Vector2(
            Random.Range(rect.xMin, rect.xMax),
            Random.Range(rect.yMin, rect.yMax)
        );
    }

    public bool Contains(Vector2 position, float margin = 0f)
    {
        return ApplyMargin(GetBoundsRect(), margin).Contains(position);
    }

    public static bool TryGetActiveBounds(out Rect rect)
    {
        MapBounds bounds = ResolveActiveBounds();
        if (bounds != null)
        {
            rect = bounds.GetBoundsRect();
            return true;
        }

        rect = default;
        return false;
    }

    public static Vector2 ClampToMap(Vector2 position, float margin = 0f)
    {
        MapBounds bounds = ResolveActiveBounds();
        return bounds != null ? bounds.ClampPosition(position, margin) : position;
    }

    public static Vector2 ClampToMap(Vector2 position, Vector2 minOffset, Vector2 maxOffset)
    {
        MapBounds bounds = ResolveActiveBounds();
        return bounds != null ? bounds.ClampPosition(position, minOffset, maxOffset) : position;
    }

    public static Vector3 ClampToMap(Vector3 position, float margin = 0f)
    {
        MapBounds bounds = ResolveActiveBounds();
        return bounds != null ? bounds.ClampPosition(position, margin) : position;
    }

    public static Vector3 ClampToMap(Vector3 position, Vector2 minOffset, Vector2 maxOffset)
    {
        MapBounds bounds = ResolveActiveBounds();
        return bounds != null ? bounds.ClampPosition(position, minOffset, maxOffset) : position;
    }

    public static Vector2 GetRandomMapPosition(Vector2 fallbackMin, Vector2 fallbackMax, float margin = 0f)
    {
        MapBounds bounds = ResolveActiveBounds();
        if (bounds != null)
        {
            return bounds.GetRandomPosition(margin);
        }

        Rect fallbackRect = ApplyMargin(Rect.MinMaxRect(
            Mathf.Min(fallbackMin.x, fallbackMax.x),
            Mathf.Min(fallbackMin.y, fallbackMax.y),
            Mathf.Max(fallbackMin.x, fallbackMax.x),
            Mathf.Max(fallbackMin.y, fallbackMax.y)
        ), margin);

        if (fallbackRect.width <= 0f || fallbackRect.height <= 0f)
        {
            return fallbackRect.center;
        }

        return new Vector2(
            Random.Range(fallbackRect.xMin, fallbackRect.xMax),
            Random.Range(fallbackRect.yMin, fallbackRect.yMax)
        );
    }

    public static bool TryGetRandomMapPosition(out Vector2 position, float margin = 0f)
    {
        MapBounds bounds = ResolveActiveBounds();
        if (bounds == null)
        {
            position = Vector2.zero;
            return false;
        }

        position = bounds.GetRandomPosition(margin);
        return true;
    }

    public static Vector2 ClampToRect(Vector2 position, Rect rect, float margin = 0f)
    {
        Rect safeRect = ApplyMargin(rect, margin);
        return new Vector2(
            Mathf.Clamp(position.x, safeRect.xMin, safeRect.xMax),
            Mathf.Clamp(position.y, safeRect.yMin, safeRect.yMax)
        );
    }

    public static Vector3 ClampToRect(Vector3 position, Rect rect, float margin = 0f)
    {
        Vector2 clamped = ClampToRect((Vector2)position, rect, margin);
        return new Vector3(clamped.x, clamped.y, position.z);
    }

    public static Vector2 ClampToRect(Vector2 position, Rect rect, Vector2 minOffset, Vector2 maxOffset)
    {
        float minX = rect.xMin - minOffset.x;
        float maxX = rect.xMax - maxOffset.x;
        float minY = rect.yMin - minOffset.y;
        float maxY = rect.yMax - maxOffset.y;

        if (minX > maxX)
        {
            float centerX = (rect.xMin + rect.xMax - minOffset.x - maxOffset.x) * 0.5f;
            minX = centerX;
            maxX = centerX;
        }

        if (minY > maxY)
        {
            float centerY = (rect.yMin + rect.yMax - minOffset.y - maxOffset.y) * 0.5f;
            minY = centerY;
            maxY = centerY;
        }

        return new Vector2(
            Mathf.Clamp(position.x, minX, maxX),
            Mathf.Clamp(position.y, minY, maxY)
        );
    }

    public static Vector3 ClampToRect(Vector3 position, Rect rect, Vector2 minOffset, Vector2 maxOffset)
    {
        Vector2 clamped = ClampToRect((Vector2)position, rect, minOffset, maxOffset);
        return new Vector3(clamped.x, clamped.y, position.z);
    }

    private static Rect ApplyMargin(Rect rect, float margin)
    {
        float safeMargin = Mathf.Max(0f, margin);
        float xMin = rect.xMin + safeMargin;
        float xMax = rect.xMax - safeMargin;
        float yMin = rect.yMin + safeMargin;
        float yMax = rect.yMax - safeMargin;

        if (xMin > xMax)
        {
            float centerX = (rect.xMin + rect.xMax) * 0.5f;
            xMin = centerX;
            xMax = centerX;
        }

        if (yMin > yMax)
        {
            float centerY = (rect.yMin + rect.yMax) * 0.5f;
            yMin = centerY;
            yMax = centerY;
        }

        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    private static MapBounds ResolveActiveBounds()
    {
        if (Instance != null) return Instance;

        Instance = FindObjectOfType<MapBounds>();
        return Instance;
    }
}
