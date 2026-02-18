using System;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

public class GridVisualizer : MonoBehaviour
{
    public static GridVisualizer Instance;

    public NativeArray<float3> gridPos;
    public NativeArray<bool> obstacle;
    public int tileSize;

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
        gridPos.Dispose();
        obstacle.Dispose();
    }

    private void OnDrawGizmos()
    {
        if (!m_shouldDraw) return;
        
        for (int i = 0; i < gridPos.Length; i++)
        {
            if (obstacle[i]) Gizmos.color = Color.red;
            else Gizmos.color = Color.white;
            Gizmos.DrawWireCube(gridPos[i], Vector3.one * tileSize * 0.9f);
        }
    }
}
