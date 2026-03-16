using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public struct FlowFieldData : IComponentData, IDisposable
{
    public NativeParallelHashMap<int2, float3> Flow;
    public NativeParallelHashMap<int2, Int16> BestCost;
    public NativeParallelHashMap<int2, byte> Cost;
    public int2 Origin;

    public FlowFieldData(int capacity, int2 origin)
    {
        Flow = new NativeParallelHashMap<int2, float3>(capacity, Allocator.Persistent);
        BestCost = new NativeParallelHashMap<int2, Int16>(capacity, Allocator.Persistent);
        Cost = new NativeParallelHashMap<int2, byte>(capacity, Allocator.Persistent);
        Origin = origin;
    }

    public void Dispose()
    {
        Flow.Dispose();
        BestCost.Dispose();
        Cost.Dispose();
    }
}