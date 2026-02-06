using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

partial struct UnitMoverSystem : ISystem
{
    // public void OnCreate(ref SystemState state)
    // {
    //     throw new System.NotImplementedException();
    // }

    // public void OnDestroy(ref SystemState state)
    // {
    //     throw new System.NotImplementedException();
    // }

    public void OnUpdate(ref SystemState state)
    {
        foreach ((RefRO<Stat> _stat, RefRW<LocalTransform> _transform, RefRW<PhysicsVelocity> _physics) in SystemAPI
                     .Query<RefRO<Stat>, RefRW<LocalTransform>, RefRW<PhysicsVelocity>>())
        {
            float3 targetPosition = _transform.ValueRO.Position + math.left() * _stat.ValueRO.moveSpeed;
            float3 moveDirection = targetPosition - _transform.ValueRO.Position;

            _transform.ValueRW.Rotation = quaternion.LookRotation(math.normalize(moveDirection), math.up());
            _physics.ValueRW.Linear = math.normalize(moveDirection)*_stat.ValueRO.moveSpeed;

            // _transform.ValueRW.Position += math.normalize(moveDirection) * _stat.ValueRO.moveSpeed * SystemAPI.Time.DeltaTime;
        }
    }
}
