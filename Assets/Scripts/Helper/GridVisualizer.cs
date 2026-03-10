using System;
using Unity.Mathematics;
using UnityEngine;

public class GridVisualizer : MonoBehaviour
{
    [SerializeField] private bool m_shouldDraw = true;
    [SerializeField] private GridSettingsSO m_gridSettings;

    private void OnDrawGizmos()
    {
        if (Application.isPlaying) return;
        if (!m_shouldDraw) return;
        
        int w = m_gridSettings.Size.x;
        int l = m_gridSettings.Size.y;

        for (int y = 0; y < l; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int2 pos = new int2(x, y);
                float3 worldPos = GridHelper.GridToWorld(pos, m_gridSettings);
                
                var buffer = new Collider[10];

                int isObstructed = Physics.OverlapBoxNonAlloc(
                    worldPos,
                    Vector3.one * m_gridSettings.TileSize / 2,
                    buffer,
                    quaternion.identity,
                    mask: m_gridSettings.ObstacleLayer
                    );

                Gizmos.color = isObstructed > 0 ? Color.red : Color.white;
                Gizmos.DrawWireCube(worldPos, Vector3.one * m_gridSettings.TileSize * 0.9f);
            }
        }
    }
}