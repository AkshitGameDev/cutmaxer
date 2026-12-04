
using UnityEngine;
using System.Collections.Generic;

public class LevelSpawnner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject[] obstacles;
    [SerializeField] private SegmentSpawnner segmentPrefab;
    [SerializeField] private GameObject bombPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private Vector3 initialSpawnPoint =
        new Vector3(80f, 9f, 2.5f);

    [SerializeField, Min(0f)] private float baseSpacing = 10f;
    [SerializeField, Min(0f)] private float finishOffset = 50f;
    [SerializeField, Min(0f)] private float emptySegmentSpacing = 10f;

    [Header("Bomb Settings")]
    [SerializeField] private bool spawnBombs = true;
    [SerializeField] private float bombSpawnY = 9f;
    [SerializeField] private float bombSpawnZ = -2.5f;

    [SerializeField, Min(0f)] private float bombClearance = 2f;

    [SerializeField] private LayerMask occupiedLayers;

    [Header("Debug Settings")]
    [SerializeField] private bool showGizmos = true;

    private readonly List<SegmentSpawnner> spawnedSegments = new();
    private readonly List<Bounds> validBombBounds = new();
    private readonly List<Bounds> invalidBombBounds = new();

    private Vector3 bombHalfExtents;
    private Vector3 bombCenterOffset;

    private bool bombBoundsAvailable;

    private float lastOccupiedX;

    // ==============================
    // Level Processing
    // ==============================

    public void DataProccessing(
        string[] directions,
        int[] obstacleIndices,
        int[] obstacleCounts)
    {
        if (!ValidateData(
                directions,
                obstacleIndices,
                obstacleCounts))
            return;

        spawnedSegments.Clear();
        validBombBounds.Clear();
        invalidBombBounds.Clear();

        CacheBombBounds();

        lastOccupiedX = initialSpawnPoint.x;

        bool firstSegment = true;
        float pendingEmptySpacing = 0f;

        for (int i = 0; i < directions.Length; i++)
        {
            // Empty segment
            if (directions[i] == "N")
            {
                pendingEmptySpacing +=
                    emptySegmentSpacing *
                    Mathf.Max(1, obstacleCounts[i]);

                continue;
            }

            SegmentSpawnner segment = SpawnSegment(
                directions[i],
                obstacleIndices[i],
                obstacleCounts[i]
            );

            if (firstSegment)
            {
                // Preserve the original first segment origin.
                if (pendingEmptySpacing > 0f)
                {
                    segment.MoveToMinX(
                        segment.MinX + pendingEmptySpacing
                    );
                }

                firstSegment = false;
            }
            else
            {
                float targetMinX =
                    lastOccupiedX +
                    GetRequiredGap() +
                    pendingEmptySpacing;

                segment.MoveToMinX(targetMinX);
            }

            pendingEmptySpacing = 0f;

            lastOccupiedX = segment.MaxX;

            spawnedSegments.Add(segment);
        }

        lastOccupiedX += pendingEmptySpacing;

        // Ensure physics queries see final segment positions.
        Physics.SyncTransforms();

        SpawnBombsBetweenSegments();

        RegisterFinishPosition(lastOccupiedX);
    }

    // ==============================
    // Segment Spawning
    // ==============================

    private SegmentSpawnner SpawnSegment(
        string directionCode,
        int obstacleIndex,
        int obstacleCount)
    {
        string direction = directionCode == "V"
            ? "vertical"
            : "horizontal";

        float angle = directionCode switch
        {
            "A" => 45f,
            "B" => -45f,
            _ => 0f
        };

        Vector3 spawnPosition = new Vector3(
            lastOccupiedX,
            initialSpawnPoint.y,
            initialSpawnPoint.z
        );

        SegmentSpawnner segment = Instantiate(
            segmentPrefab,
            spawnPosition,
            Quaternion.identity
        );

        segment.getsetData(
            direction,
            obstacleCount,
            GetObstacle(obstacleIndex),
            angle
        );

        return segment;
    }

    // ==============================
    // Dynamic Spacing
    // ==============================

    private float GetRequiredGap()
    {
        if (!spawnBombs || !bombBoundsAvailable)
            return baseSpacing;

        float bombWidth = bombHalfExtents.x * 2f;

        float requiredBombGap =
            bombWidth + bombClearance * 2f;

        return Mathf.Max(
            baseSpacing,
            requiredBombGap
        );
    }

    // ==============================
    // Bomb Bounds
    // ==============================

    private void CacheBombBounds()
    {
        bombBoundsAvailable = false;

        if (!spawnBombs || bombPrefab == null)
            return;

        if (!bombPrefab.TryGetComponent(
                out BoxCollider box))
        {
            Debug.LogWarning(
                "Bomb prefab requires a root BoxCollider.",
                this
            );

            return;
        }

        Vector3 scale = bombPrefab.transform.localScale;

        Vector3 absoluteScale = new Vector3(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z)
        );

        bombHalfExtents = Vector3.Scale(
            box.size * 0.5f,
            absoluteScale
        );

        bombCenterOffset = Vector3.Scale(
            box.center,
            scale
        );

        bombBoundsAvailable = true;
    }

    // ==============================
    // Bomb Spawning
    // ==============================

    private void SpawnBombsBetweenSegments()
    {
        if (!spawnBombs || !bombBoundsAvailable)
            return;

        for (int i = 0; i < spawnedSegments.Count - 1; i++)
        {
            SegmentSpawnner current =
                spawnedSegments[i];

            SegmentSpawnner next =
                spawnedSegments[i + 1];

            TrySpawnBomb(
                current.MaxX,
                next.MinX
            );
        }
    }

    private void TrySpawnBomb(
        float gapStart,
        float gapEnd)
    {
        float availableGap = gapEnd - gapStart;

        float requiredGap =
            bombHalfExtents.x * 2f +
            bombClearance * 2f;

        if (availableGap + 0.001f < requiredGap)
            return;

        float bombCenterX =
            (gapStart + gapEnd) * 0.5f;

        Vector3 bombPosition = new Vector3(
            bombCenterX - bombCenterOffset.x,
            bombSpawnY,
            bombSpawnZ
        );

        Vector3 colliderCenter =
            bombPosition + bombCenterOffset;

        Vector3 checkHalfExtents =
            bombHalfExtents +
            Vector3.one * bombClearance;

        Bounds checkBounds = new Bounds(
            colliderCenter,
            checkHalfExtents * 2f
        );

        if (!CanSpawnBomb(checkBounds))
        {
            invalidBombBounds.Add(checkBounds);
            return;
        }

        Instantiate(
            bombPrefab,
            bombPosition,
            Quaternion.identity
        );

        validBombBounds.Add(checkBounds);
    }

    // ==============================
    // Overlap Detection
    // ==============================

    private bool CanSpawnBomb(Bounds checkBounds)
    {
        // Check all generated segment bounds.
        foreach (SegmentSpawnner segment in spawnedSegments)
        {
            Bounds occupied = segment.OccupiedBounds;

            // Allow touching boundaries but not overlap.
            bool overlaps =
                checkBounds.min.x < occupied.max.x &&
                checkBounds.max.x > occupied.min.x &&
                checkBounds.min.y < occupied.max.y &&
                checkBounds.max.y > occupied.min.y &&
                checkBounds.min.z < occupied.max.z &&
                checkBounds.max.z > occupied.min.z;

            if (overlaps)
                return false;
        }

        // Prevent bombs from overlapping each other.
        foreach (Bounds bombBounds in validBombBounds)
        {
            if (checkBounds.Intersects(bombBounds))
                return false;
        }

        // Optional check against other scene objects.
        if (occupiedLayers.value != 0)
        {
            bool blocked = Physics.CheckBox(
                checkBounds.center,
                checkBounds.extents,
                Quaternion.identity,
                occupiedLayers,
                QueryTriggerInteraction.Collide
            );

            if (blocked)
                return false;
        }

        return true;
    }

    // ==============================
    // Obstacle Lookup
    // ==============================

    private GameObject GetObstacle(int index)
    {
        return obstacles[index - 1];
    }

    // ==============================
    // Level Completion
    // ==============================

    private void RegisterFinishPosition(float lastX)
    {
        if (GameManager.instance == null)
        {
            Debug.LogError(
                "GameManager not found!",
                this
            );

            return;
        }

        float finishX = lastX + finishOffset;

        GameManager.instance.SetFinishPosition(finishX);

        Debug.Log(
            $"Finish position registered: {finishX}",
            this
        );
    }

    // ==============================
    // Validation
    // ==============================

    private bool ValidateData(
        string[] directions,
        int[] obstacleIndices,
        int[] obstacleCounts)
    {
        if (segmentPrefab == null || obstacles == null)
        {
            Debug.LogError(
                "Missing spawn references!",
                this
            );

            return false;
        }

        if (directions == null ||
            obstacleIndices == null ||
            obstacleCounts == null ||
            directions.Length == 0 ||
            directions.Length != obstacleIndices.Length ||
            directions.Length != obstacleCounts.Length)
        {
            Debug.LogError("Invalid level data!", this);
            return false;
        }

        for (int i = 0; i < directions.Length; i++)
        {
            switch (directions[i])
            {
                case "H":
                case "V":
                case "A":
                case "B":
                case "N":
                    break;

                default:
                    Debug.LogError(
                        $"Invalid direction at segment {i + 1}.",
                        this
                    );

                    return false;
            }

            if (directions[i] == "N")
            {
                if (obstacleCounts[i] < 0)
                    return false;

                continue;
            }

            int index = obstacleIndices[i] - 1;

            if (index < 0 ||
                index >= obstacles.Length ||
                obstacles[index] == null ||
                obstacleCounts[i] <= 0)
            {
                Debug.LogError(
                    $"Invalid obstacle data at segment {i + 1}.",
                    this
                );

                return false;
            }
        }

        return true;
    }

    // ==============================
    // Debug Gizmos
    // ==============================

    private void OnDrawGizmos()
    {
        if (!showGizmos)
            return;

        // Initial spawn position
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(initialSpawnPoint, 1f);

        // Valid bomb positions
        Gizmos.color = Color.yellow;

        foreach (Bounds bounds in validBombBounds)
        {
            Gizmos.DrawWireCube(
                bounds.center,
                bounds.size
            );
        }

        // Rejected bomb positions
        Gizmos.color = Color.red;

        foreach (Bounds bounds in invalidBombBounds)
        {
            Gizmos.DrawWireCube(
                bounds.center,
                bounds.size
            );
        }

        // Finish position
        if (spawnedSegments.Count > 0)
        {
            Gizmos.color = Color.magenta;

            Vector3 finishPosition = new Vector3(
                lastOccupiedX + finishOffset,
                initialSpawnPoint.y,
                initialSpawnPoint.z
            );

            Gizmos.DrawLine(
                finishPosition + Vector3.up * 20f,
                finishPosition + Vector3.down * 20f
            );
        }
    }
}
