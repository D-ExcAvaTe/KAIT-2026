using Unity.Entities;
using UnityEngine;

public class FrameDataAuthoring : MonoBehaviour
{
    public float RecordTime;

    public class Baker : Baker<FrameDataAuthoring>
    {
        public override void Bake(FrameDataAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.None);

            AddBuffer<FlowFieldExecutionTimeBuffer>(entity);
            AddBuffer<BoidExecutionTimeBuffer>(entity);

            AddComponent(entity, new FrameData
            {
                RecordTime = authoring.RecordTime,
            });
        }
    }
}

public struct FlowFieldExecutionTimeBuffer : IBufferElementData
{
    public double Value;

    public FlowFieldExecutionTimeBuffer(double value)
    {
        Value = value;
    }
}

public struct BoidExecutionTimeBuffer : IBufferElementData
{
    public double Value;

    public BoidExecutionTimeBuffer(double value)
    {
        Value = value;
    }
}

public struct FrameData : IComponentData
{
    public float RecordTime;

    public int BoidFrameCount;
    public int BoidLastFrameCount;
    public float BoidElapsedTime;
    public bool ShouldRecordBoid;
    public double BoidExecutionTime;
    public double AverageBoidExecutionTime;
    public double BoidStandardDeviation;

    public int FlowFieldFrameCount;
    public int FlowFieldLastFrameCount;
    public float FlowFieldElapsedTime;
    public bool ShouldRecordFlowField;
    public double FlowFieldExecutionTime;
    public double AverageFlowFieldExecutionTime;
    public double FlowFieldStandardDeviation;
}
