using UnityEngine;
using Unity.Entities;
using Unity.Collections;
using Unity.Mathematics;

/// <summary>
/// Attach this to any GameObject in the scene.
/// In Play Mode, select it in the Hierarchy to see the Gizmos in the Scene view.
///
/// WHAT EACH COLOR MEANS:
///   Green  cell  = has boids inside
///   Red    cell  = has an obstacle inside
///   Yellow cell  = has both boids AND an obstacle (danger zone)
///   White  lines = empty grid (shown only if showEmptyCells = true)
///
/// White number label inside a cell = how many boids are in that cell.
/// Small cyan sphere = exact boid position.
/// Magenta wireframe box = obstacle AABB as the spatial hash sees it.
/// </summary>
public class SpatialGridVisualizer : MonoBehaviour
{
    [Header("Grid Range")]
    [Tooltip("How many cells to draw in each direction from origin. Keep reasonable (15-20).")]
    public int gridDrawRadius = 15;

    [Header("Visibility Toggles")]
    public bool showEmptyCells    = false; // usually too noisy, off by default
    public bool showBoidCells     = true;
    public bool showObstacleCells = true;
    public bool showBoidDots      = true;
    public bool showObstacleBoxes = true;

    [Header("Colors")]
    public Color boidCellColor     = new Color(0f,  1f,  0f,  0.25f);
    public Color obstacleCellColor = new Color(1f,  0f,  0f,  0.35f);
    public Color bothCellColor     = new Color(1f,  1f,  0f,  0.4f);
    public Color emptyCellColor    = new Color(1f,  1f,  1f,  0.05f);
    public Color boidDotColor      = new Color(0f,  1f,  1f,  1f);
    public Color obstacleBoxColor  = new Color(1f,  0.3f,0f,  1f);

    [Header("Sizes")]
    public float boidDotRadius     = 0.15f;
    public float cellLabelYOffset  = 0.2f;

    // ──────────────────────────────────────────────────────────────────────────

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        // ── 1. Get ECS World ──────────────────────────────────────────────────
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) { DrawLabel(Vector3.up, "[SpatialGridVisualizer] No ECS World found"); return; }

        var em = world.EntityManager;

        // ── 2. Get SpatialHashData singleton ─────────────────────────────────
        var query = em.CreateEntityQuery(typeof(SpatialHashData));
        if (!query.HasSingleton<SpatialHashData>())
        {
            DrawLabel(Vector3.up, "[SpatialGridVisualizer] SpatialHashData singleton not found!\nCheck SpatialHashSystem ran OnCreate.");
            return;
        }

        SpatialHashData hashData = query.GetSingleton<SpatialHashData>();
        float cellSize = hashData.cellSize;

        if (!hashData.hashMap.IsCreated || !hashData.obstacleMap.IsCreated)
        {
            DrawLabel(Vector3.up, "[SpatialGridVisualizer] HashMaps not created yet.");
            return;
        }

        // ── 3. Stats label in scene ───────────────────────────────────────────
        int totalBoids     = hashData.hashMap.Count();
        int totalObstacles = hashData.obstacleMap.Count();
        DrawLabel(Vector3.up * 3f,
            $"Spatial Hash — cellSize: {cellSize}\n" +
            $"Boids in map: {totalBoids}   Obstacles in map: {totalObstacles}\n" +
            $"(select this GameObject to see gizmos)");

        // ── 4. Scan grid range and visualize each cell ────────────────────────
        for (int cx = -gridDrawRadius; cx <= gridDrawRadius; cx++)
        {
            for (int cz = -gridDrawRadius; cz <= gridDrawRadius; cz++)
            {
                long hashID = SpatialHash.Key(cx, cz);

                bool hasBoids     = hashData.hashMap.ContainsKey(hashID);
                bool hasObstacles = hashData.obstacleMap.ContainsKey(hashID);

                // Cell world-space center
                Vector3 cellCenter = new Vector3(
                    cx * cellSize + cellSize * 0.5f,
                    cellLabelYOffset,
                    cz * cellSize + cellSize * 0.5f);

                // ── Draw filled cell square ───────────────────────────────────
                if (hasBoids && hasObstacles && showBoidCells && showObstacleCells)
                {
                    DrawFilledCell(cellCenter, cellSize, bothCellColor);
                }
                else if (hasBoids && showBoidCells)
                {
                    DrawFilledCell(cellCenter, cellSize, boidCellColor);
                }
                else if (hasObstacles && showObstacleCells)
                {
                    DrawFilledCell(cellCenter, cellSize, obstacleCellColor);
                }
                else if (!hasBoids && !hasObstacles && showEmptyCells)
                {
                    DrawCellOutline(cellCenter, cellSize, emptyCellColor);
                }

                // ── Draw boid count label + dots ──────────────────────────────
                if (hasBoids && showBoidCells)
                {
                    int count = 0;
                    int ghostCount = 0; // entries whose position doesn't match this cell
                    if (hashData.hashMap.TryGetFirstValue(hashID, out BoidGridData boidEntry, out var iter))
                    {
                        do
                        {
                            // HASH COLLISION CHECK:
                            // Verify this entry's position actually belongs to THIS cell.
                            // If it doesn't, it's a ghost from a hash collision — skip drawing it.
                            int entryCellX = (int)math.floor(boidEntry.position.x / cellSize);
                            int entryCellZ = (int)math.floor(boidEntry.position.z / cellSize);
                            bool belongsHere = (entryCellX == cx && entryCellZ == cz);

                            if (!belongsHere)
                            {
                                ghostCount++;
                                continue; // skip — hash collision ghost
                            }

                            count++;
                            if (showBoidDots)
                            {
                                Gizmos.color = boidDotColor;
                                Vector3 boidPos = new Vector3(
                                    boidEntry.position.x,
                                    cellLabelYOffset + 0.1f,
                                    boidEntry.position.z);
                                Gizmos.DrawSphere(boidPos, boidDotRadius);

                                if (math.lengthsq(boidEntry.velocity) > 0.01f)
                                {
                                    Vector3 vel = new Vector3(boidEntry.velocity.x, 0f, boidEntry.velocity.z);
                                    Gizmos.DrawRay(boidPos, vel.normalized * 0.5f);
                                }
                            }
                        }
                        while (hashData.hashMap.TryGetNextValue(out boidEntry, ref iter));
                    }

#if UNITY_EDITOR
                    if (count > 0)
                    {
                        UnityEditor.Handles.color = Color.white;
                        UnityEditor.Handles.Label(cellCenter + Vector3.up * 0.1f, count.ToString());
                    }
                    else if (ghostCount > 0)
                    {
                        // Cell lit up only because of hash collisions — draw it differently
                        DrawFilledCell(cellCenter, cellSize, new Color(0.5f, 0.5f, 0f, 0.15f));
                        UnityEditor.Handles.color = Color.yellow;
                        UnityEditor.Handles.Label(cellCenter + Vector3.up * 0.1f, $"GHOST({ghostCount})");
                    }
#endif
                }

                // ── Draw obstacle AABB boxes ──────────────────────────────────
                if (hasObstacles && showObstacleCells && showObstacleBoxes)
                {
                    if (hashData.obstacleMap.TryGetFirstValue(hashID, out ObstacleGridData obsEntry, out var obsIter))
                    {
                        do
                        {
                            Gizmos.color = obstacleBoxColor;
                            Vector3 obsCenter = new Vector3(
                                obsEntry.position.x,
                                cellLabelYOffset,
                                obsEntry.position.z);
                            Vector3 obsSize = new Vector3(
                                obsEntry.halfExtents.x * 2f,
                                0.05f,
                                obsEntry.halfExtents.z * 2f);
                            Gizmos.DrawWireCube(obsCenter, obsSize);
                        }
                        while (hashData.obstacleMap.TryGetNextValue(out obsEntry, ref obsIter));
                    }
                }
            }
        }
    }

    // ── Helper: draw a flat filled square for a cell ──────────────────────────
    private void DrawFilledCell(Vector3 center, float size, Color color)
    {
        // Outline
        Gizmos.color = new Color(color.r, color.g, color.b, color.a * 3f);
        Gizmos.DrawWireCube(center, new Vector3(size, 0, size));

        // Fill (4 diagonal lines as a cross-hatch to fake fill in Gizmos)
        Gizmos.color = color;
        float h = size * 0.5f;
        Vector3 tl = center + new Vector3(-h, 0,  h);
        Vector3 tr = center + new Vector3( h, 0,  h);
        Vector3 bl = center + new Vector3(-h, 0, -h);
        Vector3 br = center + new Vector3( h, 0, -h);
        Gizmos.DrawLine(tl, br);
        Gizmos.DrawLine(tr, bl);
        Gizmos.DrawLine(center + new Vector3(-h, 0, 0), center + new Vector3(h, 0, 0));
        Gizmos.DrawLine(center + new Vector3(0, 0, -h), center + new Vector3(0, 0, h));
    }

    // ── Helper: draw just the outline of a cell ───────────────────────────────
    private void DrawCellOutline(Vector3 center, float size, Color color)
    {
        Gizmos.color = color;
        Gizmos.DrawWireCube(center, new Vector3(size, 0, size));
    }

    // ── Helper: draw a text label at a world position ─────────────────────────
    private void DrawLabel(Vector3 pos, string text)
    {
#if UNITY_EDITOR
        UnityEditor.Handles.color = Color.yellow;
        UnityEditor.Handles.Label(pos, text);
#endif
    }
}
