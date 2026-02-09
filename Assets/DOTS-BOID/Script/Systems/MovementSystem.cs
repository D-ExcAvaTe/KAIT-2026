using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Jobs;
using Unity.Burst;

[UpdateAfter(typeof(FindAccelerationSystem))]
[UpdateAfter(typeof(ObstacleAvoidSystem))]
public partial class MovementSystem : SystemBase
{
    [BurstCompile]
    protected override void OnUpdate()
    {
        float deltaTime = SystemAPI.Time.DeltaTime;

        // เปลี่ยน ref Translation, ref Rotation เป็น ref LocalTransform
        Entities.ForEach((ref LocalTransform transform, ref moveData mData, in accelerationHeadings accel, in accelerationObstacles obs, in BoidData bData) =>
        {
            float3 heading = (accel.acceleration + obs.acceleration) * deltaTime;
            
            mData.velocity += heading;
            float speed = math.length(mData.velocity);
            
            if (speed > 0)
            {
                float3 direction = mData.velocity / speed;
                speed = math.clamp(speed, bData.minSpeed, bData.maxSpeed);
                mData.velocity = direction * speed;

                // อัปเดต Rotation และ Position ผ่าน LocalTransform
                transform.Rotation = quaternion.LookRotationSafe(direction, math.up());
                transform.Position += mData.velocity * deltaTime;
            }

        }).ScheduleParallel();
    }
}