using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveConfig", menuName = "TDF/WaveConfig")]
public class WaveConfigSO : ScriptableObject
{
    [Tooltip("Seconds of warmup between waves")]
    public float WarmupDuration = 5f;

    public List<WaveDefinition> Waves = new();
}

[Serializable]
public class WaveDefinition
{
    [Tooltip("How many enemies spawn this wave")]
    public int EnemyCount = 10;

    [Tooltip("Seconds between each enemy spawn")]
    public float SpawnInterval = 0.5f;

    [Tooltip("The enemy prefab to instantiate — must have BoidAuthoring on it")]
    public GameObject EnemyPrefab;
}
