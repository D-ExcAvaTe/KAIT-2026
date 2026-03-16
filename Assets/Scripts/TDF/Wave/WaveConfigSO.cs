using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveConfig", menuName = "TDF/WaveConfig")]
public class WaveConfigSO : ScriptableObject
{
    public float WarmupDuration = 5f;

    public List<WaveDefinition> Waves = new();
}

[Serializable]
public class WaveDefinition
{
    public int EnemyCount = 10;
    public float SpawnInterval = 0.5f;
    public GameObject EnemyPrefab;
}
