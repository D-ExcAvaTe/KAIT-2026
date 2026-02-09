using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using Unity.Burst;

public struct QuadData
{
    public Entity entity;
    public quaternion rot;
    public float3 position;
}

[UpdateBefore(typeof(MovementSystem))]
public partial class QuadrantSystem : SystemBase
{
    // เปลี่ยนเป็น NativeParallelMultiHashMap
    public static NativeParallelMultiHashMap<float3, QuadData> quadrantMultiHashMap;

    public readonly static int cellSize = 5;

    public static float3 GetPositionHMKey(float3 position)
    {
        return new float3(math.floor(position.x / cellSize), math.floor(position.y / cellSize), math.floor(position.z / cellSize));
    }

    protected override void OnCreate()
    {
        quadrantMultiHashMap = new NativeParallelMultiHashMap<float3, QuadData>(0, Allocator.Persistent);
        base.OnCreate();
    }

    protected override void OnDestroy()
    {
        if (quadrantMultiHashMap.IsCreated) quadrantMultiHashMap.Dispose();
        base.OnDestroy();
    }
    
    [BurstCompile]
    protected override void OnUpdate()
    {
        EntityQuery entityQuery = GetEntityQuery(typeof(BoidData));

        quadrantMultiHashMap.Clear();
        if(entityQuery.CalculateEntityCount() > quadrantMultiHashMap.Capacity)
        {
            quadrantMultiHashMap.Capacity = entityQuery.CalculateEntityCount();
        }

        // เปลี่ยน Translation/Rotation เป็น LocalTransform
        Entities.ForEach((in Entity entity, in LocalTransform transform, in BoidData bData) =>
        {
            float3 entityPosKey = GetPositionHMKey(transform.Position);
            
            quadrantMultiHashMap.Add(entityPosKey, new QuadData
            {
                entity = entity,
                rot = transform.Rotation,
                position = transform.Position
            });
        }).ScheduleParallel(); // ใช้ ScheduleParallel ได้เลยเพราะเป็น ParallelHashMap
    }
}