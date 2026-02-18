using System;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

public delegate float3 GridToWorldConversion(int2 gridPos, GridSettings settings);

public class GridVisualizer : MonoBehaviour
{
    public static GridVisualizer Instance;

    public NativeArray<float3> gridPos;
    public NativeArray<Cluster> clusters;
    public NativeArray<bool> obstacle;
    public GridSettings settings;
    public GridToWorldConversion gridToWorldPos;

    private bool m_shouldDraw;

    private void Awake()
    {
        Instance = this;
    }

    public void Draw()
    {
        m_shouldDraw = true;
    }

    private void OnDestroy()
    {
        m_shouldDraw = false;
        gridPos.Dispose();
        obstacle.Dispose();
        clusters.Dispose();
    }

    private void OnDrawGizmos()
    {
        if (!m_shouldDraw) return;

        for (int i = 0; i < gridPos.Length; i++)
        {
            if (obstacle[i]) Gizmos.color = Color.red;
            else Gizmos.color = Color.white;
            Gizmos.DrawWireCube(gridPos[i], Vector3.one * settings.TileSize * 0.9f);
        }

        Gizmos.color = Color.green;
        for (int i = 0; i < clusters.Length; i++)
        {
            for (int y = clusters[i].Bounds.BottomLeftTile.y; y <= clusters[i].Bounds.TopRightTile.y; y++)
            {
                for (int x = clusters[i].Bounds.BottomLeftTile.x; x <= clusters[i].Bounds.TopRightTile.x; x++)
                {
                    if (x != clusters[i].Bounds.TopRightTile.x && y != clusters[i].Bounds.TopRightTile.y
                    && x != clusters[i].Bounds.BottomLeftTile.x && y != clusters[i].Bounds.BottomLeftTile.y) continue;
                    
                    Vector3 pos = gridToWorldPos(new int2(x, y), settings);
                    Gizmos.DrawWireCube(pos, Vector3.one * settings.TileSize);
                }
            }
        }
    }
}