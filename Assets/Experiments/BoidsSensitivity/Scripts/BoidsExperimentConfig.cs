using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// Camera-ready defaults for the boid steering-weight sensitivity experiment.
/// The asset is optional: the baker falls back to these values when no asset is
/// assigned, which keeps the experiment scene portable.
/// </summary>
[CreateAssetMenu(fileName = "BoidsSensitivityConfig", menuName = "Experiments/Boids Sensitivity Config")]
public sealed class BoidsExperimentConfig : ScriptableObject
{
    [Header("Experiment matrix")]
    public int agentCount = 1000;
    public int runsPerConfiguration = 10;
    public uint firstSeed = 1001;
    public bool prototypeOnly;

    [Header("Timing")]
    public float warmupDuration = 5f;
    public float measurementDuration = 30f;

    [Header("Controlled spawn and goal")]
    public float spawnRadius = 15f;
    public float goalRadius = 2f;
    public Vector3 goalPosition = new Vector3(64f, 0f, -55f);

    [Header("Metric settings")]
    [Tooltip("Agents closer than this threshold are counted as overlapping.")]
    public float overlapThreshold = 1f;

    [Header("Baseline weights")]
    public float separationWeight = 8f;
    public float alignmentWeight = 5f;
    public float cohesionWeight = 2f;
    public float flowWeight = 4.5f;
    public float avoidanceWeight = 5f;

    public static BoidsExperimentConfigDefaults Defaults => new BoidsExperimentConfigDefaults
    {
        AgentCount = 1000,
        RunsPerConfiguration = 10,
        FirstSeed = 1001,
        WarmupDuration = 5f,
        MeasurementDuration = 30f,
        SpawnRadius = 15f,
        GoalPosition = new float3(64f, 0f, -55f),
        GoalRadius = 2f,
        OverlapThreshold = 1f,
        SeparationWeight = 8f,
        AlignmentWeight = 5f,
        CohesionWeight = 2f,
        FlowWeight = 4.5f,
        AvoidanceWeight = 5f
    };

    public BoidsExperimentConfigDefaults ToDefaults()
    {
        var defaults = Defaults;
        defaults.AgentCount = math.max(1, agentCount);
        defaults.RunsPerConfiguration = math.max(1, runsPerConfiguration);
        defaults.FirstSeed = firstSeed == 0 ? 1u : firstSeed;
        defaults.WarmupDuration = math.max(0f, warmupDuration);
        defaults.MeasurementDuration = math.max(0.1f, measurementDuration);
        defaults.SpawnRadius = math.max(0f, spawnRadius);
        defaults.GoalPosition = goalPosition;
        defaults.GoalRadius = math.max(0.01f, goalRadius);
        defaults.OverlapThreshold = math.max(0.01f, overlapThreshold);
        defaults.SeparationWeight = math.max(0f, separationWeight);
        defaults.AlignmentWeight = math.max(0f, alignmentWeight);
        defaults.CohesionWeight = math.max(0f, cohesionWeight);
        defaults.FlowWeight = math.max(0f, flowWeight);
        defaults.AvoidanceWeight = math.max(0f, avoidanceWeight);
        return defaults;
    }
}

public struct BoidsExperimentConfigDefaults
{
    public int AgentCount;
    public int RunsPerConfiguration;
    public uint FirstSeed;
    public float WarmupDuration;
    public float MeasurementDuration;
    public float SpawnRadius;
    public float3 GoalPosition;
    public float GoalRadius;
    public float OverlapThreshold;
    public float SeparationWeight;
    public float AlignmentWeight;
    public float CohesionWeight;
    public float FlowWeight;
    public float AvoidanceWeight;
}

public enum BoidsExperimentForce : byte
{
    Baseline = 0,
    Separation = 1,
    Alignment = 2,
    Cohesion = 3,
    Flow = 4,
    Avoidance = 5
}

/// <summary>One baked row in the OFAT matrix. The baseline is shared by all tests.</summary>
public struct BoidsExperimentConfigurationElement : IBufferElementData
{
    public FixedString64Bytes ConfigurationID;
    public BoidsExperimentForce VariedForce;
    public float VariedValue;
    public float SeparationWeight;
    public float AlignmentWeight;
    public float CohesionWeight;
    public float FlowWeight;
    public float AvoidanceWeight;

    public static BoidsExperimentConfigurationElement Create(
        FixedString64Bytes id,
        BoidsExperimentForce force,
        float variedValue,
        float separation,
        float alignment,
        float cohesion,
        float flow,
        float avoidance)
    {
        return new BoidsExperimentConfigurationElement
        {
            ConfigurationID = id,
            VariedForce = force,
            VariedValue = variedValue,
            SeparationWeight = separation,
            AlignmentWeight = alignment,
            CohesionWeight = cohesion,
            FlowWeight = flow,
            AvoidanceWeight = avoidance
        };
    }
}

/// <summary>
/// Place this authoring component in the experiment SubScene. It bakes the
/// complete 21-row matrix (or the 3-row separation prototype) into a buffer.
/// </summary>
public sealed class BoidsExperimentAuthoring : MonoBehaviour
{
    public BoidsExperimentConfig config;
    public bool autoStart = true;
    public bool stopWhenAllAgentsReachGoal = true;

    public class Baker : Baker<BoidsExperimentAuthoring>
    {
        public override void Bake(BoidsExperimentAuthoring authoring)
        {
            BoidsExperimentConfigDefaults defaults = authoring.config != null
                ? authoring.config.ToDefaults()
                : BoidsExperimentConfig.Defaults;

            Entity entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new BoidsExperimentRunState
            {
                Phase = authoring.autoStart ? BoidsExperimentPhase.ResetPending : BoidsExperimentPhase.Idle,
                ConfigurationIndex = 0,
                RunIndex = 0,
                MetricsVersion = 0,
                Elapsed = 0f,
                AgentCount = defaults.AgentCount,
                RunsPerConfiguration = defaults.RunsPerConfiguration,
                FirstSeed = defaults.FirstSeed,
                WarmupDuration = defaults.WarmupDuration,
                MeasurementDuration = defaults.MeasurementDuration,
                SpawnRadius = defaults.SpawnRadius,
                GoalRadius = defaults.GoalRadius,
                OverlapThreshold = defaults.OverlapThreshold,
                StopWhenAllAgentsReachGoal = authoring.stopWhenAllAgentsReachGoal,
                InitialAgentCount = 0,
                OutputInitialized = false
            });
            AddComponent(entity, new BoidsExperimentMetrics());

            DynamicBuffer<BoidsExperimentConfigurationElement> configurations =
                AddBuffer<BoidsExperimentConfigurationElement>(entity);
            AddConfigurations(configurations, defaults, authoring.config != null && authoring.config.prototypeOnly);
        }
    }

    public static void AddConfigurations(
        DynamicBuffer<BoidsExperimentConfigurationElement> configurations,
        BoidsExperimentConfigDefaults defaults,
        bool prototypeOnly)
    {
        configurations.Add(BoidsExperimentConfigurationElement.Create(
            new FixedString64Bytes("BASELINE"), BoidsExperimentForce.Baseline, 1f,
            defaults.SeparationWeight, defaults.AlignmentWeight, defaults.CohesionWeight,
            defaults.FlowWeight, defaults.AvoidanceWeight));

        if (prototypeOnly)
        {
            configurations.Add(BoidsExperimentConfigurationElement.Create(
                new FixedString64Bytes("SEP_0"), BoidsExperimentForce.Separation, 0f,
                0f, defaults.AlignmentWeight, defaults.CohesionWeight,
                defaults.FlowWeight, defaults.AvoidanceWeight));
            configurations.Add(BoidsExperimentConfigurationElement.Create(
                new FixedString64Bytes("SEP_16"), BoidsExperimentForce.Separation, defaults.SeparationWeight * 2f,
                defaults.SeparationWeight * 2f, defaults.AlignmentWeight, defaults.CohesionWeight,
                defaults.FlowWeight, defaults.AvoidanceWeight));
            return;
        }

        AddOneFactorAtATime(configurations, defaults, BoidsExperimentForce.Separation,
            new FixedString64Bytes("SEP"), new[] { 0f, defaults.SeparationWeight * 0.5f, defaults.SeparationWeight, defaults.SeparationWeight * 1.5f, defaults.SeparationWeight * 2f });
        AddOneFactorAtATime(configurations, defaults, BoidsExperimentForce.Alignment,
            new FixedString64Bytes("ALIGN"), new[] { 0f, defaults.AlignmentWeight * 0.5f, defaults.AlignmentWeight, defaults.AlignmentWeight * 1.5f, defaults.AlignmentWeight * 2f });
        AddOneFactorAtATime(configurations, defaults, BoidsExperimentForce.Cohesion,
            new FixedString64Bytes("COH"), new[] { 0f, defaults.CohesionWeight * 0.5f, defaults.CohesionWeight, defaults.CohesionWeight * 1.5f, defaults.CohesionWeight * 2f });
        AddOneFactorAtATime(configurations, defaults, BoidsExperimentForce.Flow,
            new FixedString64Bytes("FLOW"), new[] { 0f, defaults.FlowWeight * 0.5f, defaults.FlowWeight, defaults.FlowWeight * 1.5f, defaults.FlowWeight * 2f });
        AddOneFactorAtATime(configurations, defaults, BoidsExperimentForce.Avoidance,
            new FixedString64Bytes("AVOID"), new[] { 0f, defaults.AvoidanceWeight * 0.5f, defaults.AvoidanceWeight, defaults.AvoidanceWeight * 1.5f, defaults.AvoidanceWeight * 2f });
    }

    private static void AddOneFactorAtATime(
        DynamicBuffer<BoidsExperimentConfigurationElement> configurations,
        BoidsExperimentConfigDefaults defaults,
        BoidsExperimentForce force,
        FixedString64Bytes prefix,
        float[] values)
    {
        for (int i = 0; i < values.Length; i++)
        {
            float value = values[i];
            float baselineValue = force == BoidsExperimentForce.Separation ? defaults.SeparationWeight
                : force == BoidsExperimentForce.Alignment ? defaults.AlignmentWeight
                : force == BoidsExperimentForce.Cohesion ? defaults.CohesionWeight
                : force == BoidsExperimentForce.Flow ? defaults.FlowWeight
                : defaults.AvoidanceWeight;
            // The baseline is already the first shared row in the buffer.
            if (math.abs(value - baselineValue) < 0.0001f)
                continue;
            FixedString64Bytes id = prefix;
            id.Append("_");
            id.Append(FormatConfigurationValue(value));

            float separation = force == BoidsExperimentForce.Separation ? value : defaults.SeparationWeight;
            float alignment = force == BoidsExperimentForce.Alignment ? value : defaults.AlignmentWeight;
            float cohesion = force == BoidsExperimentForce.Cohesion ? value : defaults.CohesionWeight;
            float flow = force == BoidsExperimentForce.Flow ? value : defaults.FlowWeight;
            float avoidance = force == BoidsExperimentForce.Avoidance ? value : defaults.AvoidanceWeight;

            configurations.Add(BoidsExperimentConfigurationElement.Create(
                id, force, value, separation, alignment, cohesion, flow, avoidance));
        }
    }

    private static string FormatConfigurationValue(float value)
    {
        // IDs are deliberately stable and filesystem/CSV friendly.
        return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
            .Replace(".", "");
    }
}

public sealed class BoidsExperimentGoalAuthoring : MonoBehaviour
{
    public BoidsExperimentConfig config;
    public Vector3 goalPosition = new Vector3(64f, 0f, -55f);
    public float goalRadius = 2f;

    private class Baker : Baker<BoidsExperimentGoalAuthoring>
    {
        public override void Bake(BoidsExperimentGoalAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.None);
            float3 position = authoring.config != null
                ? authoring.config.goalPosition
                : authoring.goalPosition;
            float radius = authoring.config != null
                ? authoring.config.goalRadius
                : authoring.goalRadius;
            AddComponent(entity, new BoidsExperimentGoal
            {
                Position = position,
                Radius = math.max(0.01f, radius)
            });
            // FlowFieldSystem already consumes TargetData, so the experiment
            // goal is also the fixed flow-field target.
            AddComponent(entity, new TargetData { Position = position });
        }
    }
}

public enum BoidsExperimentPhase : int
{
    Idle = 0,
    ResetPending = 1,
    Warmup = 2,
    Measurement = 3,
    FinalizePending = 4,
    Finished = 5
}

public struct BoidsExperimentRunState : IComponentData
{
    public BoidsExperimentPhase Phase;
    public int ConfigurationIndex;
    public int RunIndex;
    public int MetricsVersion;
    public float Elapsed;
    public int AgentCount;
    public int RunsPerConfiguration;
    public uint FirstSeed;
    public float WarmupDuration;
    public float MeasurementDuration;
    public float SpawnRadius;
    public float GoalRadius;
    public float OverlapThreshold;
    public bool StopWhenAllAgentsReachGoal;
    public int InitialAgentCount;
    public bool OutputInitialized;
}

public struct BoidsExperimentGoal : IComponentData
{
    public float3 Position;
    public float Radius;
}

public struct BoidsExperimentAgentTag : IComponentData { }
public struct BoidsExperimentGoalReachedTag : IComponentData { }

public struct BoidsExperimentMetrics : IComponentData
{
    public int MetricsVersion;
    public int InitialAgentCount;
    public int CompletedAgentCount;
    public int SampleCount;
    public int NearestNeighborSampleCount;
    public int AlignmentSampleCount;
    public int HeadingChangeSampleCount;
    public float MaxOverlapRate;
    public double OverlapRateSum;
    public double NearestNeighborDistanceSum;
    public double AlignmentScoreSum;
    public double HeadingChangeSum;
    public double HeadingChangeSquaredSum;
    public double TravelDistanceSum;
    public double GoalTimeSum;
}
