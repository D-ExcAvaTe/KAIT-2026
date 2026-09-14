using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

/// <summary>
/// Samples the requested behavioral metrics after boid movement. A small
/// temporary spatial hash keeps the per-frame neighbor work practical at the
/// recommended 1,000-agent population while retaining exact local queries.
/// </summary>
[UpdateAfter(typeof(BoidSteeringSystem))]
public partial struct BoidsMetricsSystem : ISystem
{
    private EntityQuery _agentQuery;
    private NativeParallelHashMap<Entity, float3> _previousPositions;
    private NativeParallelHashMap<Entity, float3> _previousVelocities;
    private int _metricsVersion;

    public void OnCreate(ref SystemState state)
    {
        _agentQuery = SystemAPI.QueryBuilder()
            .WithAll<BoidsExperimentAgentTag, LocalTransform, BoidData>()
            .Build();
        _previousPositions = new NativeParallelHashMap<Entity, float3>(1024, Allocator.Persistent);
        _previousVelocities = new NativeParallelHashMap<Entity, float3>(1024, Allocator.Persistent);
        _metricsVersion = -1;
        state.RequireForUpdate<BoidsExperimentRunState>();
        state.RequireForUpdate<BoidsExperimentMetrics>();
        state.RequireForUpdate<BoidsExperimentGoal>();
        state.RequireForUpdate<BoidConfig>();
    }

    public void OnDestroy(ref SystemState state)
    {
        if (_previousPositions.IsCreated) _previousPositions.Dispose();
        if (_previousVelocities.IsCreated) _previousVelocities.Dispose();
    }

    public void OnUpdate(ref SystemState state)
    {
        BoidsExperimentRunState run = SystemAPI.GetSingleton<BoidsExperimentRunState>();
        if (run.Phase != BoidsExperimentPhase.Measurement)
            return;

        BoidsExperimentMetrics metrics = SystemAPI.GetSingleton<BoidsExperimentMetrics>();
        if (_metricsVersion != run.MetricsVersion || metrics.MetricsVersion != run.MetricsVersion)
        {
            ResetMetrics(ref metrics, run.MetricsVersion);
            _metricsVersion = run.MetricsVersion;
        }

        int count = _agentQuery.CalculateEntityCount();
        if (count == 0)
            return;

        NativeArray<Entity> entities = _agentQuery.ToEntityArray(Allocator.Temp);
        NativeArray<LocalTransform> transforms = _agentQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
        NativeArray<BoidData> boids = _agentQuery.ToComponentDataArray<BoidData>(Allocator.Temp);

        if (_previousPositions.Capacity < count * 2)
            _previousPositions.Capacity = count * 2;
        if (_previousVelocities.Capacity < count * 2)
            _previousVelocities.Capacity = count * 2;

        BoidConfig config = SystemAPI.GetSingleton<BoidConfig>();
        float neighborRadius = math.max(0.01f, config.flockingRadius);
        float neighborRadiusSq = neighborRadius * neighborRadius;
        float cellSize = neighborRadius;
        float overlapThresholdSq = math.max(0.01f, SystemAPI.GetSingleton<BoidsExperimentRunState>().OverlapThreshold);
        overlapThresholdSq *= overlapThresholdSq;
        float deltaTime = math.max(0.0001f, (float)SystemAPI.Time.DeltaTime);
        BoidsExperimentGoal goal = SystemAPI.GetSingleton<BoidsExperimentGoal>();

        NativeParallelMultiHashMap<long, int> cells =
            new NativeParallelMultiHashMap<long, int>(math.max(16, count * 2), Allocator.Temp);
        for (int i = 0; i < count; i++)
        {
            long key = SpatialHash.Key(transforms[i].Position.x, transforms[i].Position.z, cellSize);
            cells.Add(key, i);
        }

        double overlapFraction = 0d;
        double nearestDistanceSum = 0d;
        double alignmentSum = 0d;
        int nearestSamples = 0;
        int alignmentSamples = 0;
        float maxOverlapFraction = 0f;

        for (int i = 0; i < count; i++)
        {
            float3 position = transforms[i].Position;
            float3 velocity = boids[i].velocity;
            float nearestDistanceSq = float.MaxValue;
            float3 neighborVelocitySum = float3.zero;
            int neighborCount = 0;
            bool overlapping = false;

            int cellX = (int)math.floor(position.x / cellSize);
            int cellZ = (int)math.floor(position.z / cellSize);
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                long key = SpatialHash.Key(cellX + x, cellZ + z);
                if (!cells.TryGetFirstValue(key, out int otherIndex, out NativeParallelMultiHashMapIterator<long> iterator))
                    continue;

                do
                {
                    if (otherIndex == i) continue;

                    float3 delta = transforms[otherIndex].Position - position;
                    delta.y = 0f;
                    float distanceSq = math.lengthsq(delta);
                    if (distanceSq <= 0f || distanceSq > neighborRadiusSq) continue;

                    nearestDistanceSq = math.min(nearestDistanceSq, distanceSq);
                    neighborVelocitySum += boids[otherIndex].velocity;
                    neighborCount++;
                    if (distanceSq < overlapThresholdSq)
                        overlapping = true;
                }
                while (cells.TryGetNextValue(out otherIndex, ref iterator));
            }

            if (overlapping)
                overlapFraction += 1d;
            if (neighborCount > 0)
            {
                nearestDistanceSum += math.sqrt(nearestDistanceSq);
                nearestSamples++;

                float3 currentDirection = math.normalizesafe(new float3(velocity.x, 0f, velocity.z));
                float3 meanNeighborDirection = math.normalizesafe(new float3(
                    neighborVelocitySum.x, 0f, neighborVelocitySum.z));
                if (math.lengthsq(currentDirection) > 0.001f && math.lengthsq(meanNeighborDirection) > 0.001f)
                {
                    alignmentSum += math.clamp(math.dot(currentDirection, meanNeighborDirection), -1f, 1f);
                    alignmentSamples++;
                }
            }

            if (_previousPositions.TryGetValue(entities[i], out float3 previousPosition))
                metrics.TravelDistanceSum += math.distance(position, previousPosition);
            _previousPositions[entities[i]] = position;

            if (_previousVelocities.TryGetValue(entities[i], out float3 previousVelocity))
            {
                float3 previousDirection = math.normalizesafe(new float3(previousVelocity.x, 0f, previousVelocity.z));
                float3 currentDirection = math.normalizesafe(new float3(velocity.x, 0f, velocity.z));
                if (math.lengthsq(previousDirection) > 0.001f && math.lengthsq(currentDirection) > 0.001f)
                {
                    float headingChange = math.degrees(math.acos(math.clamp(
                        math.dot(previousDirection, currentDirection), -1f, 1f))) / deltaTime;
                    metrics.HeadingChangeSum += headingChange;
                    metrics.HeadingChangeSquaredSum += headingChange * headingChange;
                    metrics.HeadingChangeSampleCount++;
                }
            }
            _previousVelocities[entities[i]] = velocity;

            if (!state.EntityManager.HasComponent<BoidsExperimentGoalReachedTag>(entities[i]) &&
                math.distancesq(position, goal.Position) <= goal.Radius * goal.Radius)
            {
                state.EntityManager.AddComponent<BoidsExperimentGoalReachedTag>(entities[i]);
                metrics.CompletedAgentCount++;
                metrics.GoalTimeSum += run.Elapsed;
            }
        }

        overlapFraction /= count;
        maxOverlapFraction = (float)overlapFraction;
        metrics.MaxOverlapRate = math.max(metrics.MaxOverlapRate, maxOverlapFraction);
        metrics.OverlapRateSum += overlapFraction;
        metrics.SampleCount++;
        metrics.NearestNeighborDistanceSum += nearestDistanceSum;
        metrics.NearestNeighborSampleCount += nearestSamples;
        metrics.AlignmentScoreSum += alignmentSum;
        metrics.AlignmentSampleCount += alignmentSamples;

        if (metrics.InitialAgentCount == 0)
            metrics.InitialAgentCount = count;

        if (run.StopWhenAllAgentsReachGoal &&
            metrics.InitialAgentCount > 0 &&
            metrics.CompletedAgentCount >= metrics.InitialAgentCount)
        {
            run.Phase = BoidsExperimentPhase.FinalizePending;
            SystemAPI.SetSingleton(run);
        }

        SystemAPI.SetSingleton(metrics);
        cells.Dispose();
        entities.Dispose();
        transforms.Dispose();
        boids.Dispose();
    }

    private void ResetMetrics(ref BoidsExperimentMetrics metrics, int version)
    {
        metrics = new BoidsExperimentMetrics
        {
            MetricsVersion = version,
            InitialAgentCount = 0,
            CompletedAgentCount = 0,
            SampleCount = 0,
            NearestNeighborSampleCount = 0,
            AlignmentSampleCount = 0,
            HeadingChangeSampleCount = 0,
            MaxOverlapRate = 0f,
            OverlapRateSum = 0d,
            NearestNeighborDistanceSum = 0d,
            AlignmentScoreSum = 0d,
            HeadingChangeSum = 0d,
            HeadingChangeSquaredSum = 0d,
            TravelDistanceSum = 0d,
            GoalTimeSum = 0d
        };
        _previousPositions.Clear();
        _previousVelocities.Clear();
    }
}
