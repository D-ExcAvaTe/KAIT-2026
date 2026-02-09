using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using Unity.Jobs;
using Unity.Physics;
using Unity.Physics.Systems; // เพิ่มเพื่อใช้ PhysicsWorldSingleton
using Collider = Unity.Physics.Collider;
using SphereCollider = Unity.Physics.SphereCollider;
using Unity.Burst;
using UnityEngine;

[UpdateAfter(typeof(QuadrantSystem))]
[UpdateBefore(typeof(MovementSystem))]
public unsafe partial class ObstacleAvoidSystem : SystemBase
{
    [BurstCompile]
    protected override void OnUpdate()
    {
        // เช็คว่ามี Physics World ไหม
        if (!SystemAPI.HasSingleton<PhysicsWorldSingleton>()) return;

        PhysicsWorld world = SystemAPI.GetSingleton<PhysicsWorldSingleton>().PhysicsWorld;

        var filter = new CollisionFilter()
        {
            BelongsTo = (1 << 0),
            CollidesWith = (1 << 8), 
            GroupIndex = 1
        };
        
        BlobAssetReference<Collider> colliderBlob = CreateSphereCollider(new float3(0, 0, -0.2f), 0.5f, filter);

        var entityCount = GetEntityQuery(typeof(BoidData)).CalculateEntityCount();
        NativeArray<ColliderCastInput> ccInputs = new NativeArray<ColliderCastInput>(entityCount, Allocator.TempJob);
        NativeArray<ColliderCastHit> ccHits = new NativeArray<ColliderCastHit>(entityCount, Allocator.TempJob);

        // Prepare Inputs
        Entities.ForEach((ref accelerationObstacles obs, in LocalTransform transform, in int entityInQueryIndex) =>
        {
            obs.acceleration = float3.zero;
            ccInputs[entityInQueryIndex] = new ColliderCastInput
            {
                Collider = (Collider*)colliderBlob.GetUnsafePtr(),
                Orientation = transform.Rotation,
                Start = transform.Position,
                End = transform.Position + (math.forward(transform.Rotation) * 10f)
            };
        }).ScheduleParallel(); // ScheduleParallel ตรงนี้จะรันก่อน Dependency ถัดไปอัตโนมัติ

        // Cast Colliders
        Dependency = ScheduleBatchColliderCast(world, ccInputs, ref ccHits, Dependency);

        // Process Results
        var random = new Unity.Mathematics.Random((uint)UnityEngine.Random.Range(1, 100000)); // หมายเหตุ: การใช้ UnityEngine.Random ใน OnUpdate อาจมีปัญหาใน Build ถ้าไม่ใช้ Main Thread แต่ตรงนี้เป็นการสร้าง Seed ชั่วคราว
        float3 randOffset = random.NextFloat3Direction() * 0.2f;

        Entities.WithReadOnly(ccHits).ForEach((ref accelerationObstacles accel, in int entityInQueryIndex, in BoidData bData, in moveData mData, in LocalTransform transform) =>
        {
            if (ccHits[entityInQueryIndex].Entity != Entity.Null)
            {
                float3 normal = ccHits[entityInQueryIndex].SurfaceNormal;
                float3 direction = math.forward(transform.Rotation);
                float3 reflection = direction - 2 * (math.dot(direction, normal)) * normal;
                accel.acceleration += math.clamp(math.normalizesafe(reflection + randOffset) * bData.maxSpeed - mData.velocity, -bData.maxTurnSpeed, bData.maxTurnSpeed) * 15f;
            }
        }).ScheduleParallel();

        // Dispose
        ccInputs.Dispose(Dependency);
        ccHits.Dispose(Dependency);
    }

    private BlobAssetReference<Collider> CreateSphereCollider(in float3 center, in float radius, in CollisionFilter filter)
    {
        return SphereCollider.Create(new SphereGeometry
        {
            Center = center,
            Radius = radius
        }, filter);
    }

    [BurstCompile]
    public struct ColliderCastJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<ColliderCastInput> inputs;
        [ReadOnly] public PhysicsWorld World;
        public NativeArray<ColliderCastHit> results;

        public void Execute(int index)
        {
            if (World.CastCollider(inputs[index], out ColliderCastHit hit))
            {
                results[index] = hit;
            }
            else
            {
                results[index] = default; // Clear previous result
            }
        }
    }

    public static JobHandle ScheduleBatchColliderCast(in PhysicsWorld world, in NativeArray<ColliderCastInput> inputs, ref NativeArray<ColliderCastHit> results, JobHandle inputDeps)
    {
        JobHandle ccj = new ColliderCastJob
        {
            inputs = inputs,
            World = world,
            results = results
        }.Schedule(inputs.Length, 64, inputDeps);

        return ccj;
    }
}