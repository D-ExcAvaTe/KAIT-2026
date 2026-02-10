using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using Unity.Jobs;
using Unity.Physics;
using Unity.Physics.Systems;
using Collider = Unity.Physics.Collider;
using SphereCollider = Unity.Physics.SphereCollider;
using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

// Struct สำหรับห่อ Pointer เพื่อหลบ Safety Check
public unsafe struct UnsafeColliderWrapper
{
    [NativeDisableUnsafePtrRestriction]
    public Collider* Ptr;
}

[UpdateAfter(typeof(QuadrantSystem))]
[UpdateBefore(typeof(MovementSystem))]
[BurstCompile]
public unsafe partial class ObstacleAvoidSystem : SystemBase
{
    private BlobAssetReference<Collider> _colliderBlob;
    private bool _isColliderCreated;

    protected override void OnCreate()
    {
        var filter = new CollisionFilter()
        {
            BelongsTo = (1 << 0),
            CollidesWith = (1 << 8), 
            GroupIndex = 1
        };
        
        _colliderBlob = SphereCollider.Create(new SphereGeometry
        {
            Center = new float3(0, 0, -0.2f),
            Radius = 0.5f
        }, filter);

        _isColliderCreated = true;
    }

    protected override void OnDestroy()
    {
        if (_isColliderCreated && _colliderBlob.IsCreated)
        {
            _colliderBlob.Dispose();
        }
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
        if (!SystemAPI.HasSingleton<PhysicsWorldSingleton>()) return;

        PhysicsWorld world = SystemAPI.GetSingleton<PhysicsWorldSingleton>().PhysicsWorld;

        // *** ห่อ Pointer ใส่ Struct ***
        var colliderWrapper = new UnsafeColliderWrapper 
        { 
            Ptr = (Collider*)_colliderBlob.GetUnsafePtr() 
        };

        var entityCount = GetEntityQuery(typeof(BoidData)).CalculateEntityCount();
        NativeArray<ColliderCastInput> ccInputs = new NativeArray<ColliderCastInput>(entityCount, Allocator.TempJob);
        NativeArray<ColliderCastHit> ccHits = new NativeArray<ColliderCastHit>(entityCount, Allocator.TempJob);

        Entities.ForEach((ref accelerationObstacles obs, in LocalTransform transform, in int entityInQueryIndex) =>
        {
            obs.acceleration = float3.zero;
            ccInputs[entityInQueryIndex] = new ColliderCastInput
            {
                Collider = colliderWrapper.Ptr, // แกะ Pointer ออกมาใช้
                Orientation = transform.Rotation,
                Start = transform.Position,
                End = transform.Position + (math.forward(transform.Rotation) * 10f)
            };
        }).ScheduleParallel(); 

        Dependency = ScheduleBatchColliderCast(world, ccInputs, ref ccHits, Dependency);

        var randomSeed = (uint)System.Diagnostics.Stopwatch.GetTimestamp();

        Entities.WithReadOnly(ccHits).ForEach((ref accelerationObstacles accel, in int entityInQueryIndex, in BoidData bData, in moveData mData, in LocalTransform transform) =>
        {
            if (ccHits[entityInQueryIndex].Entity != Entity.Null)
            {
                var random = new Unity.Mathematics.Random(randomSeed + (uint)entityInQueryIndex);
                float3 randOffset = random.NextFloat3Direction() * 0.2f;

                float3 normal = ccHits[entityInQueryIndex].SurfaceNormal;
                float3 direction = math.forward(transform.Rotation);
                float3 reflection = direction - 2 * (math.dot(direction, normal)) * normal;
                
                accel.acceleration += math.clamp(math.normalizesafe(reflection + randOffset) * bData.maxSpeed - mData.velocity, -bData.maxTurnSpeed, bData.maxTurnSpeed) * 15f;
            }
        }).ScheduleParallel();

        ccInputs.Dispose(Dependency);
        ccHits.Dispose(Dependency);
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
                results[index] = default;
            }
        }
    }

    public static JobHandle ScheduleBatchColliderCast(in PhysicsWorld world, in NativeArray<ColliderCastInput> inputs, ref NativeArray<ColliderCastHit> results, JobHandle inputDeps)
    {
        return new ColliderCastJob
        {
            inputs = inputs,
            World = world,
            results = results
        }.Schedule(inputs.Length, 64, inputDeps);
    }
}