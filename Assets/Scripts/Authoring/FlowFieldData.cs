using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public struct FlowFieldData : IComponentData, IDisposable
{
    public NativeParallelHashMap<int2, float3> Flow;
    public NativeParallelHashMap<int2, Int16> Integration;
    public NativeParallelHashMap<int2, Int16> BestCost;
    public NativeParallelHashMap<int2, byte> Cost;

    public FlowFieldData(int capacity)
    {
        Flow = new NativeParallelHashMap<int2, float3>(capacity, Allocator.Persistent);
        Integration = new NativeParallelHashMap<int2, Int16>(capacity, Allocator.Persistent);
        BestCost = new NativeParallelHashMap<int2, Int16>(capacity, Allocator.Persistent);
        Cost = new NativeParallelHashMap<int2, byte>(capacity, Allocator.Persistent);
    }

    public void Dispose()
    {
        Flow.Dispose();
        Integration.Dispose();
        BestCost.Dispose();
        Cost.Dispose();
    }
}