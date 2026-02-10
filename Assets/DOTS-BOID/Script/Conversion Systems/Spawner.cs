using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using UnityEngine;

// 1. Data Component: เก็บข้อมูลสำหรับ Spawner
public struct SpawnerData : IComponentData
{
    public Entity Prefab;
    public int SpawnAmount;
    public float SpawnRadius;
}

// 2. Authoring: ตัวตั้งค่าใน Inspector (MonoBehaviour)
public class Spawner : MonoBehaviour
{
    public GameObject gameObjectPrefab; // ลาก Prefab ใส่ตรงนี้
    public int spawnAmount = 10;
    public float spawnRadius = 3f;

    // Baker: แปลงข้อมูลจาก Inspector ไปเป็น Entity Component
    class Baker : Baker<Spawner>
    {
        public override void Bake(Spawner authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic); // ตัว Spawner เองก็มีตำแหน่ง

            AddComponent(entity, new SpawnerData
            {
                // แปลง GameObject Prefab เป็น Entity Prefab
                Prefab = GetEntity(authoring.gameObjectPrefab, TransformUsageFlags.Dynamic),
                SpawnAmount = authoring.spawnAmount,
                SpawnRadius = authoring.spawnRadius
            });
        }
    }
}

// 3. System: ระบบทำงาน (Logic การเสก)
[RequireMatchingQueriesForUpdate]
public partial struct SpawnerSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        // ดึงข้อมูล Spawner ทั้งหมดในฉากมาทำงาน
        // เราใช้ QueryBuilder เพื่อดึงข้อมูลออกมาเป็น Array ก่อน เพื่อป้องกัน Error เวลา Create/Destroy Entity ระหว่าง Loop
        var query = SystemAPI.QueryBuilder().WithAll<SpawnerData, LocalTransform>().Build();
        
        if (query.IsEmpty) return;

        var entities = query.ToEntityArray(Allocator.Temp);
        var spawners = query.ToComponentDataArray<SpawnerData>(Allocator.Temp);
        var transforms = query.ToComponentDataArray<LocalTransform>(Allocator.Temp);
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        // Loop ผ่าน Spawner ทุกตัวที่เจอ
        for (int i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];
            var spawnerData = spawners[i];
            var centerPos = transforms[i].Position;

            // สร้าง Random (ใช้ System Timer เป็น Seed)
            var random = new Unity.Mathematics.Random((uint)System.Diagnostics.Stopwatch.GetTimestamp() + (uint)i);

            // เสก Entity ออกมาทีเดียวตามจำนวน
            var instances = state.EntityManager.Instantiate(spawnerData.Prefab, spawnerData.SpawnAmount, Allocator.Temp);

            foreach (var instance in instances)
            {
                // สุ่มตำแหน่ง
                float3 randomDir = random.NextFloat3Direction();
                float3 spawnPos = centerPos + (randomDir * random.NextFloat(0, spawnerData.SpawnRadius));

                // คำนวณการหมุน
                float3 dirToCenter = centerPos - spawnPos;
                if (math.lengthsq(dirToCenter) < 0.001f) dirToCenter = math.forward();
                quaternion rotation = quaternion.LookRotationSafe(dirToCenter, math.up());

                // *** จุดที่แก้ (สำคัญ) ***
                // 1. ดึง LocalTransform ตัวปัจจุบันออกมา (ซึ่งมี Scale ที่ถูกต้องจาก Prefab)
                var transform = state.EntityManager.GetComponentData<LocalTransform>(instance);
                
                // 2. แก้แค่ Position กับ Rotation (ไม่แตะ Scale)
                transform.Position = spawnPos;
                transform.Rotation = rotation;

                // 3. ยัดกลับเข้าไป
                state.EntityManager.SetComponentData(instance, transform);
            }
            instances.Dispose();

            // ลบ Component SpawnerData ทิ้ง เพื่อให้มันทำงานแค่ครั้งเดียว (เหมือน Start)
            ecb.RemoveComponent<SpawnerData>(entity);
        }

        // Apply การเปลี่ยนแปลง (ลบ Component)
        ecb.Playback(state.EntityManager);
        ecb.Dispose();
        
        // Dispose Arrays
        entities.Dispose();
        spawners.Dispose();
        transforms.Dispose();
    }
}