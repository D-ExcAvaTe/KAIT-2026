using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using Unity.Jobs;
using Unity.Burst;

[UpdateAfter(typeof(QuadrantSystem))]
[UpdateBefore(typeof(MovementSystem))]
public partial class FindAccelerationSystem : SystemBase
{
    protected override void OnStartRunning()
    {
        // แก้จาก Rotation เป็น LocalTransform
        Entities.ForEach((ref moveData mData, in BoidData bData, in LocalTransform transform) =>
        {
            float3 normalizedDir = math.forward(transform.Rotation);
            float speed = (bData.minSpeed + bData.maxSpeed) / 2;
            mData.velocity = normalizedDir * speed;
        }).ScheduleParallel();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
        var quadrantMultiHashMap = QuadrantSystem.quadrantMultiHashMap;

        Entities.WithReadOnly(quadrantMultiHashMap).ForEach((ref accelerationHeadings accel, in BoidData bData, in moveData mData, in LocalTransform transform, in Entity entity) =>
        {
            float3 alignHeading = float3.zero;
            float3 cohesionHeading = float3.zero;
            float3 separationHeading = float3.zero;

            var alignHelp = new AlignmentHelper();
            // ส่ง transform.Position แทน pos.Value
            alignHelp.avgHeadings(quadrantMultiHashMap, QuadrantSystem.GetPositionHMKey(transform.Position), entity, in transform.Position, in bData.sizeRadius, out alignHeading, out cohesionHeading, out separationHeading);

            accel.acceleration = float3.zero;

            if (!alignHeading.Equals(float3.zero))
            {
                accel.acceleration += math.clamp(math.normalizesafe(alignHeading) * bData.maxSpeed - mData.velocity, -bData.maxTurnSpeed, bData.maxTurnSpeed) * bData.alignmentWeight;
            }
            if (!cohesionHeading.Equals(float3.zero))
            {
                accel.acceleration += math.clamp(math.normalizesafe(cohesionHeading - transform.Position) * bData.maxSpeed - mData.velocity, -bData.maxTurnSpeed, bData.maxTurnSpeed) * bData.cohesionWeight;
            }
            if (!separationHeading.Equals(float3.zero))
            {
                accel.acceleration += math.clamp(math.normalizesafe(separationHeading) * bData.maxSpeed - mData.velocity, -bData.maxTurnSpeed, bData.maxTurnSpeed) * bData.separationWeight;
            }
        }).ScheduleParallel();
    }


    private struct AlignmentHelper
    {
        // แก้เป็น NativeParallelMultiHashMap
        public void avgHeadings(NativeParallelMultiHashMap<float3, QuadData> quadrantMap, float3 hashKey, Entity entity, in float3 entPos, in float avoidRadius, out float3 alignH, out float3 cohesionH, out float3 separationH)
        {
            QuadData item;
            NativeParallelMultiHashMapIterator<float3> iter;
            int count = 0;
            alignH = float3.zero;
            cohesionH = float3.zero;
            separationH = float3.zero;
            int cellSize = 5; // ตรงนี้ควรตรงกับ QuadrantSystem

            for (int x = -1; x < 2; x++)
            {
                for (int y = -1; y < 2; y++)
                {
                    for (int z = -1; z < 2; z++)
                    {
                        if (quadrantMap.TryGetFirstValue(new float3(hashKey.x + x, hashKey.y + y, hashKey.z + z), out item, out iter))
                        {
                            do
                            {
                                if (!item.entity.Equals(entity))
                                {
                                    float3 offset = entPos - item.position;
                                    float dst = math.length(offset); // ใช้ math.length แทนสูตรเดิมเพื่อความแม่นยำและอ่านง่าย

                                    alignH += math.forward(item.rot);
                                    cohesionH += item.position;

                                    if (dst < avoidRadius)
                                    {
                                        separationH += offset / dst;
                                    }
                                    count++;
                                }
                            } while (quadrantMap.TryGetNextValue(out item, ref iter));
                        }
                    }
                }
            }
            if (count != 0)
            {
                cohesionH /= count;
            }
        }
    }
}