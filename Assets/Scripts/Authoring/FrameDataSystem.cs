using System;
using Unity.Entities;
using UnityEngine;

partial struct FrameDataSystem : ISystem
{
    private EntityQuery _frameDataQuery;
    private EntityQuery _generatorQuery;

    public void OnCreate(ref SystemState state)
    {
        _frameDataQuery = SystemAPI.QueryBuilder()
            .WithAll<FrameData>()
            .Build();
        _generatorQuery = SystemAPI.QueryBuilder()
            .WithPresent<FlowFieldGeneratorComponent>()
            .Build();

        // BoidConfig is baked into the same simulation scene as FrameData.
        // Waiting for it prevents this fallback from racing SubScene loading
        // and creating a second FrameData entity before baking finishes.
        state.RequireForUpdate<BoidConfig>();
    }

    public void OnUpdate(ref SystemState state)
    {
        if (_frameDataQuery.IsEmpty)
        {
            Entity entity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(entity, new FrameData());
            state.EntityManager.AddBuffer<FlowFieldExecutionTimeBuffer>(entity);
            state.EntityManager.AddBuffer<BoidExecutionTimeBuffer>(entity);
        }

        if (_frameDataQuery.CalculateEntityCount() != 1)
        {
            Debug.LogError("[FrameDataSystem] Expected exactly one FrameData entity.");
            return;
        }

        Entity frameDataEntity = _frameDataQuery.GetSingletonEntity();
        FrameData frameData = state.EntityManager.GetComponentData<FrameData>(frameDataEntity);

        var flowFieldBuffer = SystemAPI.GetBuffer<FlowFieldExecutionTimeBuffer>(frameDataEntity);
        var boidBuffer = SystemAPI.GetBuffer<BoidExecutionTimeBuffer>(frameDataEntity);

        if (frameData.ShouldRecordBoid)
        {
            if (frameData.BoidFrameCount == 0)
            {
                boidBuffer.Clear();
                frameData.BoidExecutionTime = 0;
                frameData.BoidSampleCount = 0;
            }

            frameData.AverageBoidExecutionTime = boidBuffer.Length > 0
                ? frameData.BoidExecutionTime / boidBuffer.Length
                : 0d;
            CalculateBoidSD(ref frameData, boidBuffer);

            if (frameData.BoidElapsedTime >= frameData.RecordTime)
            {
                frameData.ShouldRecordBoid = false;
                frameData.BoidElapsedTime = 0f;
                frameData.BoidFrameCount = 0;

                Debug.Log($"<color=yellow>Average Boid Execution Time: {frameData.AverageBoidExecutionTime} ms</color>");
                Debug.Log($"<color=yellow>Boid Execution Time Standard Deviation: {frameData.BoidStandardDeviation} ms</color>");
            }
            else
            {
                frameData.BoidFrameCount++;
            }
        }

        if (frameData.ShouldRecordFlowField)
        {
            if (frameData.FlowFieldFrameCount == 0)
            {
                flowFieldBuffer.Clear();
                frameData.FlowFieldExecutionTime = 0;
                frameData.FlowFieldSampleCount = 0;

                // Kick-start the flow field system only when its singleton is valid.
                if (_generatorQuery.CalculateEntityCount() == 1)
                {
                    Entity generator = _generatorQuery.GetSingletonEntity();
                    state.EntityManager.SetComponentEnabled<FlowFieldGeneratorComponent>(generator, true);
                }
                else
                {
                    frameData.ShouldRecordFlowField = false;
                    Debug.LogError("[FrameDataSystem] Expected exactly one FlowFieldGenerator entity.");
                }
            }

            frameData.AverageFlowFieldExecutionTime = flowFieldBuffer.Length > 0
                ? frameData.FlowFieldExecutionTime / flowFieldBuffer.Length
                : 0d;
            CalculateFlowFieldSD(ref frameData, flowFieldBuffer);

            if (frameData.FlowFieldElapsedTime >= frameData.RecordTime)
            {
                frameData.ShouldRecordFlowField = false;
                frameData.FlowFieldElapsedTime = 0f;
                frameData.FlowFieldFrameCount = 0;

                Debug.Log($"<color=yellow>Average FlowField Execution Time: {frameData.AverageFlowFieldExecutionTime} ms</color>");
                Debug.Log($"<color=yellow>FlowField Execution Time Standard Deviation: {frameData.FlowFieldStandardDeviation} ms</color>");

            }
            else
            {
                frameData.FlowFieldFrameCount++;
            }
        }

        SystemAPI.SetSingleton(frameData);
    }

    private void CalculateFlowFieldSD(ref FrameData frameData, DynamicBuffer<FlowFieldExecutionTimeBuffer> buffer)
    {
        int sampleCount = Math.Min(frameData.FlowFieldFrameCount, buffer.Length);
        if (sampleCount < 2)
        {
            frameData.FlowFieldStandardDeviation = 0d;
            return;
        }

        double sum = 0;
        double mean = frameData.AverageFlowFieldExecutionTime;

        for (int i = 0; i < sampleCount; i++)
        {
            sum += Math.Pow(buffer[i].Value - mean, 2);
        }

        double sampleVariance = sum / (sampleCount - 1);
        double standardDeviation = Math.Sqrt(sampleVariance);

        frameData.FlowFieldStandardDeviation = standardDeviation;
    }

    private void CalculateBoidSD(ref FrameData frameData, DynamicBuffer<BoidExecutionTimeBuffer> buffer)
    {
        int sampleCount = Math.Min(frameData.BoidFrameCount, buffer.Length);
        if (sampleCount < 2)
        {
            frameData.BoidStandardDeviation = 0d;
            return;
        }

        double sum = 0;
        double mean = frameData.AverageBoidExecutionTime;

        for (int i = 0; i < sampleCount; i++)
        {
            sum += Math.Pow(buffer[i].Value - mean, 2);
        }

        double sampleVariance = sum / (sampleCount - 1);
        double standardDeviation = Math.Sqrt(sampleVariance);

        frameData.BoidStandardDeviation = standardDeviation;

        // Debug.Log($"<color=yellow>Boid Standard Deviation Calculation: sum={sum}, mean={mean}, frameCount={frameData.FrameCount}</color>");
        // Debug.Log($"<color=yellow>Boid Standard Deviation Calculation: sum/frameCount-1={sampleVariance}</color>");
        // Debug.Log($"<color=yellow>Boid Standard Deviation Calculation: sqrt({sampleVariance})={standardDeviation}</color>");
    }
}
