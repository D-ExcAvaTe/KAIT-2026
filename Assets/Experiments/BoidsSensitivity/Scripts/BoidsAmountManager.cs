using System.Threading.Tasks;
using TMPro;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public class BoidsAmountManager : MonoBehaviour
{
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private bool isDOTS = true;
    private int _currentAmount = 0;

    private EntityQuery _spawnerQuery;
    private EntityQuery _agentQuery;
    private EntityQuery _runQuery;

    BoidManagerOOP boidManager;

    private void Start()
    {
        if (isDOTS) StartDOTS();
        else
        {
            boidManager = FindObjectOfType<BoidManagerOOP>();
            if (boidManager != null)
            {
                _currentAmount = boidManager.BoidCount;
                amountText?.SetText($"Boids: {_currentAmount}");
            }
        }
    }

    private async void StartDOTS()
    {
        if (World.DefaultGameObjectInjectionWorld == null || !World.DefaultGameObjectInjectionWorld.IsCreated)
            return;

        EntityManager entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

        double startTime = Time.realtimeSinceStartupAsDouble;
        do
        {
            _spawnerQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidSpawner>());
            _agentQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidsExperimentAgentTag>());
            _runQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidsExperimentRunState>());
            await Task.Yield();

        } while (_spawnerQuery.IsEmptyIgnoreFilter || _agentQuery.IsEmptyIgnoreFilter || _runQuery.IsEmptyIgnoreFilter);
        double endTime = Time.realtimeSinceStartupAsDouble;
        Debug.Log($"BoidsAmountManager: Waited {endTime - startTime:F4} seconds for ECS queries to be valid.");

        Entity runEntity = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidsExperimentRunState>()).GetSingletonEntity();
        BoidsExperimentRunState run = entityManager.GetComponentData<BoidsExperimentRunState>(runEntity);
        _currentAmount = run.AgentCount;
        amountText?.SetText($"Boids: {_currentAmount}");
    }

    public void UpdateAmount(int amnt)
    {
        _currentAmount += amnt;
        if (_currentAmount < 0) _currentAmount = 0;
        amountText?.SetText($"Boids: {_currentAmount}");
    }

    public void ApplyOOP()
    {
        if (boidManager != null)
        {
            boidManager.SetSpawnCount(_currentAmount);
        }
    }

    public void ApplyDOTS()
    {
        EntityManager entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
        {
            Debug.LogWarning("World is not created. Cannot apply boid amount.");
            return;
        }

        // Stop the automated OFAT runner so it cannot overwrite the preset on
        // the next frame. The spawner then starts a fresh flock below.
        Entity runEntity = _runQuery.GetSingletonEntity();
        BoidsExperimentRunState run = entityManager.GetComponentData<BoidsExperimentRunState>(runEntity);
        run.Phase = BoidsExperimentPhase.Idle;
        run.AgentCount = _currentAmount;
        entityManager.SetComponentData(runEntity, run);

        DestroyExperimentAgents(entityManager);

        NativeArray<Entity> spawnerEntities = _spawnerQuery.ToEntityArray(Allocator.Temp);
        foreach (Entity spawnerEntity in spawnerEntities)
        {
            BoidSpawner spawner = entityManager.GetComponentData<BoidSpawner>(spawnerEntity);
            spawner.hasSpawned = false;
            spawner.spawnCount = run.AgentCount;
            spawner.spawnRadius = run.SpawnRadius;
            spawner.randomSeed = run.FirstSeed;
            entityManager.SetComponentData(spawnerEntity, spawner);
        }
        spawnerEntities.Dispose();
    }

    private void DestroyExperimentAgents(EntityManager entityManager)
    {
        // Destroy each prefab root separately. DestroyEntity(Entity) expands its
        // LinkedEntityGroup, while DestroyEntity(EntityQuery) requires every
        // linked rendering child to match the root-only experiment tag query.
        NativeArray<Entity> agents = _agentQuery.ToEntityArray(Allocator.Temp);
        EntityCommandBuffer ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (Entity agent in agents)
        {
            if (entityManager.Exists(agent))
                ecb.DestroyEntity(agent);
        }

        ecb.Playback(entityManager);
        ecb.Dispose();
        agents.Dispose();
    }
}
