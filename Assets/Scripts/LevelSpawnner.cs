
using UnityEngine;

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
    [SerializeField, Min(0f)] private float obstacleSpacing = 3.5f;
    [SerializeField, Min(0f)] private float finishOffset = 50f;

    [Header("Bomb Settings")]
    [SerializeField] private float bombSpawnY = 9f;
    [SerializeField] private float bombSpawnZ = -2.5f;

    private Vector3 nextSpawnPoint;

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

        nextSpawnPoint = initialSpawnPoint;

        float lastSegmentX = initialSpawnPoint.x;
        int lastSegmentIndex = directions.Length - 1;

        for (int i = 0; i < directions.Length; i++)
        {
            lastSegmentX = nextSpawnPoint.x;

            SpawnSegment(
                directions[i],
                obstacleIndices[i],
                obstacleCounts[i]
            );

            // Spawn bomb only between segments
            if (i < lastSegmentIndex)
            {
                SpawnBomb(lastSegmentX, nextSpawnPoint.x);
            }
        }

        RegisterFinishPosition(lastSegmentX);
    }

    // ==============================
    // Segment Spawning
    // ==============================

    private void SpawnSegment(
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

        SegmentSpawnner segment = Instantiate(
            segmentPrefab,
            nextSpawnPoint,
            Quaternion.identity
        );

        segment.getsetData(
            direction,
            obstacleCount,
            GetObstacle(obstacleIndex),
            angle
        );

        UpdateSpawnPosition(obstacleCount);
    }

    // ==============================
    // Bomb Spawning
    // ==============================

    private void SpawnBomb(float currentX, float nextX)
    {
        if (bombPrefab == null)
            return;

        float bombX = (currentX + nextX) * 0.5f;

        Vector3 bombPosition = new Vector3(
            bombX,
            bombSpawnY,
            bombSpawnZ
        );

        Instantiate(
            bombPrefab,
            bombPosition,
            Quaternion.identity
        );
    }

    // ==============================
    // Spawn Position
    // ==============================

    private void UpdateSpawnPosition(int obstacleCount)
    {
        nextSpawnPoint.x +=
            obstacleCount * obstacleSpacing + baseSpacing;

        nextSpawnPoint.y = obstacleCount / 2 + 10f;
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

    private void RegisterFinishPosition(float lastSegmentX)
    {
        float finishX = lastSegmentX + finishOffset;

        if (GameManager.instance == null)
        {
            Debug.LogError("GameManager not found!", this);
            return;
        }

        GameManager.instance.SetFinishPosition(finishX);

        Debug.Log($"Finish position registered: {finishX}", this);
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
            Debug.LogError("Missing spawn references!", this);
            return false;
        }

        if (bombPrefab == null)
        {
            Debug.LogWarning("Bomb prefab not assigned!", this);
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
            int index = obstacleIndices[i] - 1;

            if (index < 0 ||
                index >= obstacles.Length ||
                obstacles[index] == null ||
                obstacleCounts[i] < 0)
            {
                Debug.LogError(
                    $"Invalid obstacle data at segment {i + 1}.",
                    this
                );

                return false;
            }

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
        }

        return true;
    }
}
