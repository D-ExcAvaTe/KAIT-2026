using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

/// <summary>
/// Runs the OFAT matrix in paired, deterministic trials. This system is kept
/// on the main thread because it performs controlled entity destruction and
/// CSV I/O; the boid simulation itself remains Burst/job based.
/// </summary>
[UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
[UpdateBefore(typeof(BoidSpawnerSystem))]
public partial struct BoidsExperimentRunnerSystem : ISystem
{
    private EntityQuery _agentQuery;
    private bool _reportedMissingSetup;

    public void OnCreate(ref SystemState state)
    {
        _agentQuery = SystemAPI.QueryBuilder()
            .WithAll<BoidsExperimentAgentTag>()
            .Build();
        state.RequireForUpdate<BoidsExperimentRunState>();
    }

    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonRW<BoidsExperimentRunState>(out RefRW<BoidsExperimentRunState> stateRef))
            return;

        BoidsExperimentRunState run = stateRef.ValueRO;
        if (run.Phase == BoidsExperimentPhase.Idle || run.Phase == BoidsExperimentPhase.Finished)
            return;

        DynamicBuffer<BoidsExperimentConfigurationElement> configurations =
            SystemAPI.GetSingletonBuffer<BoidsExperimentConfigurationElement>();
        if (configurations.Length == 0)
        {
            stateRef.ValueRW.Phase = BoidsExperimentPhase.Finished;
            return;
        }

        if (run.ConfigurationIndex < 0 || run.ConfigurationIndex >= configurations.Length)
        {
            Debug.LogError("[BoidsSensitivity] Configuration index is outside the baked experiment matrix.");
            stateRef.ValueRW.Phase = BoidsExperimentPhase.Finished;
            return;
        }

        float deltaTime = math.max(0f, (float)SystemAPI.Time.DeltaTime);

        switch (run.Phase)
        {
            case BoidsExperimentPhase.ResetPending:
                PrepareRun(ref state, ref run, configurations[run.ConfigurationIndex]);
                stateRef.ValueRW = run;
                break;

            case BoidsExperimentPhase.Warmup:
                run.Elapsed += deltaTime;
                if (run.Elapsed >= run.WarmupDuration)
                {
                    run.Phase = BoidsExperimentPhase.Measurement;
                    run.Elapsed = 0f;
                    run.MetricsVersion++;
                }
                stateRef.ValueRW = run;
                break;

            case BoidsExperimentPhase.Measurement:
                run.Elapsed += deltaTime;
                if (run.Elapsed >= run.MeasurementDuration)
                {
                    run.Phase = BoidsExperimentPhase.FinalizePending;
                    stateRef.ValueRW = run;
                }
                break;

            case BoidsExperimentPhase.FinalizePending:
                FinalizeRun(ref run, configurations[run.ConfigurationIndex], configurations.Length);
                stateRef.ValueRW = run;
                break;
        }
    }

    private void PrepareRun(
        ref SystemState state,
        ref BoidsExperimentRunState run,
        BoidsExperimentConfigurationElement configuration)
    {
        if (!run.OutputInitialized)
        {
            BoidsExperimentCsvExporter.Reset();
            run.OutputInitialized = true;
        }

        // Destroy only entities created by the experiment spawner. Each root is
        // destroyed separately so Unity also removes its LinkedEntityGroup children.
        DestroyExperimentAgents(ref state);

        if (SystemAPI.TryGetSingletonRW<BoidConfig>(out RefRW<BoidConfig> boidConfigRef))
        {
            BoidConfig boidConfig = boidConfigRef.ValueRO;
            boidConfig.separationWeight = configuration.SeparationWeight;
            boidConfig.alignmentWeight = configuration.AlignmentWeight;
            boidConfig.cohesionWeight = configuration.CohesionWeight;
            boidConfig.flowFieldWeight = configuration.FlowWeight;
            boidConfig.avoidanceWeight = configuration.AvoidanceWeight;
            boidConfigRef.ValueRW = boidConfig;
        }
        else if (!_reportedMissingSetup)
        {
            Debug.LogError("[BoidsSensitivity] BoidConfig singleton not found. Add BoidConfigAuthoring to the experiment SubScene.");
            _reportedMissingSetup = true;
        }

        uint seed = run.FirstSeed + (uint)run.RunIndex;
        int spawnerCount = 0;
        foreach (var spawner in SystemAPI.Query<RefRW<BoidSpawner>>())
        {
            spawner.ValueRW.hasSpawned = false;
            spawner.ValueRW.spawnCount = run.AgentCount;
            spawner.ValueRW.spawnRadius = run.SpawnRadius;
            spawner.ValueRW.randomSeed = seed;
            spawnerCount++;
        }

        if (spawnerCount == 0 && !_reportedMissingSetup)
        {
            Debug.LogError("[BoidsSensitivity] BoidSpawner singleton not found. Add BoidSpawnerAuthoring to the experiment SubScene.");
            _reportedMissingSetup = true;
        }

        if (SystemAPI.TryGetSingleton(out BoidsExperimentMetrics metrics))
        {
            metrics.InitialAgentCount = 0;
            metrics.CompletedAgentCount = 0;
            metrics.SampleCount = 0;
            metrics.MetricsVersion = run.MetricsVersion;
            SystemAPI.SetSingleton(metrics);
        }

        run.InitialAgentCount = 0;
        run.Elapsed = 0f;
        run.Phase = BoidsExperimentPhase.Warmup;
    }

    private void DestroyExperimentAgents(ref SystemState state)
    {
        NativeArray<Entity> agents = _agentQuery.ToEntityArray(Allocator.Temp);
        EntityCommandBuffer ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (Entity agent in agents)
        {
            if (state.EntityManager.Exists(agent))
                ecb.DestroyEntity(agent);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
        agents.Dispose();
    }

    private void FinalizeRun(
        ref BoidsExperimentRunState run,
        BoidsExperimentConfigurationElement configuration,
        int configurationCount)
    {
        BoidsExperimentMetrics metrics = SystemAPI.GetSingleton<BoidsExperimentMetrics>();
        BoidsExperimentCsvExporter.Append(
            configuration,
            run.RunIndex + 1,
            run.FirstSeed + (uint)run.RunIndex,
            run,
            metrics);

        Debug.Log($"[BoidsSensitivity] {configuration.ConfigurationID} run {run.RunIndex + 1}/{run.RunsPerConfiguration} exported.");

        run.RunIndex++;
        if (run.RunIndex >= run.RunsPerConfiguration)
        {
            run.RunIndex = 0;
            run.ConfigurationIndex++;
        }

        if (run.ConfigurationIndex >= configurationCount)
        {
            run.Phase = BoidsExperimentPhase.Finished;
            Debug.Log("[BoidsSensitivity] Experiment complete. Raw results are in Assets/Experiments/BoidsSensitivity/Results.");
        }
        else
        {
            run.Phase = BoidsExperimentPhase.ResetPending;
            run.Elapsed = 0f;
        }
    }
}
