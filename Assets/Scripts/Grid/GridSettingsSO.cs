using Unity.Mathematics;
using UnityEngine;

[CreateAssetMenu(fileName = "GridSettings", menuName = "ScriptableObjects/GridSettings")]
public class GridSettingsSO : ScriptableObject
{
    public int2 Size;
    public float TileSize;
    public LayerMask ObstacleLayer;
}