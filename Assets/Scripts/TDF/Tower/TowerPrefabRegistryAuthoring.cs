using Unity.Entities;
using UnityEngine;


// ─────────────────────────────────────────────────────────────────────────────
// TowerPrefabRegistryAuthoring
// Place ONE of these inside your SubScene on an empty GO.
// Holds references to ALL tower prefabs so they get baked as entity prefabs
// and can be instantiated at runtime by TowerPlacementManager.
//
// TowerPlacementManager looks up by TowerTypeId to find the right entity.
// ─────────────────────────────────────────────────────────────────────────────
// ── Registry (unchanged) ──────────────────────────────────────────────────────
public class TowerPrefabRegistryAuthoring : MonoBehaviour
{
    public TowerConfigSO[] TowerConfigs;

    class Baker : Baker<TowerPrefabRegistryAuthoring>
    {
        public override void Bake(TowerPrefabRegistryAuthoring authoring)
        {
            Entity re     = GetEntity(TransformUsageFlags.None);
            var    buffer = AddBuffer<TowerPrefabElement>(re);
            foreach (var cfg in authoring.TowerConfigs)
            {
                if (cfg == null || cfg.TowerPrefab == null) continue;
                buffer.Add(new TowerPrefabElement
                {
                    TowerTypeId  = cfg.TowerTypeId,
                    PrefabEntity = GetEntity(cfg.TowerPrefab, TransformUsageFlags.Dynamic),
                });
            }
        }
    }
}
