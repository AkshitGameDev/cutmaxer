
using UnityEngine;
using System.Collections.Generic;

public class SegmentSpawnner : MonoBehaviour
{
    [Header("Spawn References")]
    [SerializeField] private GameObject obstacle;
    [SerializeField] private GameObject plane;
    [SerializeField] private Transform ObstacleSpawnparent;

    [Header("Segment Settings")]
    public string direction = "horizontal";
    public int obsCount = 3;

    [Header("Spacing Settings")]
    [SerializeField, Min(0.1f)] private float spacing = 10f;

    [Header("Debug Settings")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField, Min(0f)] private float boundsPadding = 0.5f;

    private float angle;

    private readonly List<Collider> segmentColliders = new();
    private readonly List<Renderer> segmentRenderers = new();

    private bool boundsCalculated;

    public Bounds OccupiedBounds { get; private set; }

    public float MinX => OccupiedBounds.min.x;
    public float MaxX => OccupiedBounds.max.x;
    public float Width => OccupiedBounds.size.x;

    // ==============================
    // Initialization
    // ==============================

    public void getsetData(
        string _direction,
        int _obsCount,
        GameObject _obstacle,
        float _angle = 0f)
    {
        direction = _direction;
        obsCount = _obsCount;
        obstacle = _obstacle;
        angle = _angle;

        StartProcess();
    }

    private void StartProcess()
    {
        ConfigureSegment();
        SpawnObstacles();
        CacheComponents();

        Physics.SyncTransforms();

        CalculateBounds();
    }

    // ==============================
    // Segment Configuration
    // ==============================

    private void ConfigureSegment()
    {
        plane.transform.localRotation =
            Quaternion.Euler(-90f, 0f, 0f);

        if (direction == "vertical")
        {
            plane.transform.localScale =
                new Vector3(1f, 1f, obsCount);

            transform.rotation = Quaternion.identity;

            ObstacleSpawnparent.localRotation =
                Quaternion.Euler(-90f, 0f, 0f);
        }
        else
        {
            plane.transform.localScale =
                new Vector3(obsCount, 1f, 1f);

            transform.rotation =
                Quaternion.Euler(0f, 0f, angle);
        }
    }

    // ==============================
    // Obstacle Spawning
    // ==============================

    private void SpawnObstacles()
    {
        float initialOffset =
            (obsCount - 1) * spacing * 0.5f;

        Vector3 spawnDirection =
            direction == "vertical"
                ? Vector3.forward
                : Vector3.right;

        for (int i = 0; i < obsCount; i++)
        {
            float offset = initialOffset - i * spacing;

            SpawnObstacle(spawnDirection * offset);
        }
    }

    private void SpawnObstacle(Vector3 localPosition)
    {
        GameObject obs = Instantiate(
            obstacle,
            ObstacleSpawnparent
        );

        Transform obsTransform = obs.transform;

        if (direction == "horizontal")
        {
            obsTransform.localPosition = new Vector3(
                localPosition.x,
                -2.5f,
                -2.5f
            );
        }
        else
        {
            obsTransform.localPosition = localPosition;
        }

        obsTransform.localRotation = Quaternion.identity;
    }

    // ==============================
    // Component Caching
    // ==============================

    private void CacheComponents()
    {
        segmentColliders.Clear();
        segmentRenderers.Clear();

        GetComponentsInChildren<Collider>(
            false,
            segmentColliders
        );

        GetComponentsInChildren<Renderer>(
            false,
            segmentRenderers
        );
    }

    // ==============================
    // Bounds Calculation
    // ==============================

    public void CalculateBounds()
    {
        Bounds bounds = new Bounds(
            transform.position,
            Vector3.zero
        );

        bool initialized = false;

        // Include physical collision bounds.
        foreach (Collider col in segmentColliders)
        {
            if (col == null ||
                !col.enabled ||
                !col.gameObject.activeInHierarchy)
                continue;

            EncapsulateBounds(
                ref bounds,
                col.bounds,
                ref initialized
            );
        }

        // Include visible geometry and the plane.
        foreach (Renderer rend in segmentRenderers)
        {
            if (rend == null ||
                !rend.enabled ||
                !rend.gameObject.activeInHierarchy)
                continue;

            EncapsulateBounds(
                ref bounds,
                rend.bounds,
                ref initialized
            );
        }

        bounds.Expand(boundsPadding * 2f);

        OccupiedBounds = bounds;
        boundsCalculated = initialized;
    }

    private static void EncapsulateBounds(
        ref Bounds combined,
        Bounds target,
        ref bool initialized)
    {
        if (!initialized)
        {
            combined = target;
            initialized = true;
        }
        else
        {
            combined.Encapsulate(target);
        }
    }

    // ==============================
    // Segment Positioning
    // ==============================

    public void MoveToMinX(float targetMinX)
    {
        float offset = targetMinX - MinX;

        transform.position += Vector3.right * offset;

        // Translate cached bounds without recalculating.
        Bounds movedBounds = OccupiedBounds;

        movedBounds.center += Vector3.right * offset;

        OccupiedBounds = movedBounds;
    }

    // ==============================
    // Debug Gizmos
    // ==============================

    private void OnDrawGizmos()
    {
        if (!showGizmos || !boundsCalculated)
            return;

        Bounds bounds = OccupiedBounds;

        Gizmos.color = Color.green;

        Gizmos.DrawWireCube(
            bounds.center,
            bounds.size
        );

        // Left boundary
        Gizmos.color = Color.yellow;

        Gizmos.DrawSphere(
            new Vector3(
                bounds.min.x,
                bounds.center.y,
                bounds.center.z
            ),
            0.4f
        );

        // Right boundary
        Gizmos.color = Color.red;

        Gizmos.DrawSphere(
            new Vector3(
                bounds.max.x,
                bounds.center.y,
                bounds.center.z
            ),
            0.4f
        );
    }
}
