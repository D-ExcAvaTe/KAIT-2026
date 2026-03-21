using UnityEngine;

[CreateAssetMenu(fileName = "BenchmarkConfig", menuName = "ScriptableObjects/BenchmarkConfig")]
public class Config : ScriptableObject
{
    public Vector2Int TargetPosition;
    public Vector2Int GridSize;
    public float TileSize;
    public int DonutHoleSize;

    public Vector2Int[] SpawnPoints;
}