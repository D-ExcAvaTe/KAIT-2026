using System;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

partial struct FrameDataSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton(out FrameData frameData))
        {
            frameData = new FrameData();
            SystemAPI.SetSingleton(frameData);
        }

        Entity frameDataEntity = SystemAPI.GetSingletonEntity<FrameData>();

        var flowFieldBuffer = SystemAPI.GetBuffer<FlowFieldExecutionTimeBuffer>(frameDataEntity);
        var boidBuffer = SystemAPI.GetBuffer<BoidExecutionTimeBuffer>(frameDataEntity);

        if (frameData.ShouldRecordBoid)
        {
            if (frameData.BoidFrameCount == 0)
            {
                boidBuffer.Clear();
                frameData.BoidExecutionTime = 0;
            }

            frameData.AverageBoidExecutionTime = frameData.BoidExecutionTime / frameData.BoidFrameCount;
            frameData.BoidLastFrameCount = frameData.BoidFrameCount;
            CalculateBoidSD(ref frameData, boidBuffer);

            if (frameData.BoidElapsedTime >= frameData.RecordTime)
            {
                frameData.ShouldRecordBoid = false;
                frameData.BoidElapsedTime = 0f;
                frameData.BoidFrameCount = 0;

                Debug.Log($"<color=yellow>Average Boid Execution Time: {frameData.AverageBoidExecutionTime} ms</color>");
                Debug.Log($"<color=yellow>Boid Execution Time Standard Deviation: {frameData.BoidStandardDeviation} ms</color>");
            }

        }

        if (frameData.ShouldRecordFlowField)
        {
            if (frameData.FlowFieldFrameCount == 0)
            {
                flowFieldBuffer.Clear();
                frameData.FlowFieldExecutionTime = 0;

                // kick start the flow field system
                var generator = FindGenerator(ref state);
                state.EntityManager.SetComponentEnabled<FlowFieldGeneratorComponent>(generator, true);
            }

            frameData.AverageFlowFieldExecutionTime = frameData.FlowFieldExecutionTime / frameData.FlowFieldFrameCount;
            frameData.FlowFieldLastFrameCount = frameData.FlowFieldFrameCount;
            CalculateFlowFieldSD(ref frameData, flowFieldBuffer);

            if (frameData.FlowFieldElapsedTime >= frameData.RecordTime)
            {
                frameData.ShouldRecordFlowField = false;
                frameData.FlowFieldElapsedTime = 0f;
                frameData.FlowFieldFrameCount = 0;

                Debug.Log($"<color=yellow>Average FlowField Execution Time: {frameData.AverageFlowFieldExecutionTime} ms</color>");
                Debug.Log($"<color=yellow>FlowField Execution Time Standard Deviation: {frameData.FlowFieldStandardDeviation} ms</color>");
            }
        }

        SystemAPI.SetSingleton(frameData);
    }

    private void CalculateFlowFieldSD(ref FrameData frameData, DynamicBuffer<FlowFieldExecutionTimeBuffer> buffer)
    {
        double sum = 0;
        double mean = frameData.AverageFlowFieldExecutionTime;

        for (int i = 0; i < frameData.FlowFieldFrameCount; i++)
        {
            sum += Math.Pow(buffer[i].Value - mean, 2);
        }

        double sampleVariance = sum / (frameData.FlowFieldFrameCount - 1); 
        double standardDeviation = Math.Sqrt(sampleVariance);

        frameData.FlowFieldStandardDeviation = standardDeviation;
    }

    private void CalculateBoidSD(ref FrameData frameData, DynamicBuffer<BoidExecutionTimeBuffer> buffer)
    {
        double sum = 0;
        double mean = frameData.AverageBoidExecutionTime;

        for (int i = 0; i < frameData.BoidFrameCount; i++)
        {
            sum += Math.Pow(buffer[i].Value - mean, 2);
        }

        double sampleVariance = sum / (frameData.BoidFrameCount - 1); 
        double standardDeviation = Math.Sqrt(sampleVariance);

        frameData.BoidStandardDeviation = standardDeviation;

        // Debug.Log($"<color=yellow>Boid Standard Deviation Calculation: sum={sum}, mean={mean}, frameCount={frameData.FrameCount}</color>");
        // Debug.Log($"<color=yellow>Boid Standard Deviation Calculation: sum/frameCount-1={sampleVariance}</color>");
        // Debug.Log($"<color=yellow>Boid Standard Deviation Calculation: sqrt({sampleVariance})={standardDeviation}</color>");
    }

    private Entity FindGenerator(ref SystemState state)
    {
        var genQuery = new EntityQueryBuilder(Allocator.Temp)
            .WithPresent<FlowFieldGeneratorComponent>()
            .Build(ref state);
        
        return genQuery.IsEmpty 
            ? Entity.Null 
            : genQuery.ToEntityArray(Allocator.Temp)[0];
    }
}
