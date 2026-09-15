using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Runtime goal control for the sensitivity test scene. The orange marker can
/// be clicked or dragged across the ground while Play Mode is running. The
/// ECS goal and the flow-field TargetData are updated together.
/// </summary>
public sealed class BoidsExperimentGoalRuntime : MonoBehaviour
{
    private static BoidsExperimentGoalRuntime _instance;

    private World _world;
    private EntityQuery _goalQuery;
    private EntityQuery _generatorQuery;
    private bool _queriesCreated;
    private GameObject _marker;
    private Material _markerMaterial;
    private bool _dragging;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null)
            return;

        GameObject root = new GameObject("Boids Experiment Runtime Goal");
        _instance = root.AddComponent<BoidsExperimentGoalRuntime>();
        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    private void Update()
    {
        if (!TryBindExperimentWorld())
        {
            _dragging = false;
            SetMarkerVisible(false);
            return;
        }

        EntityManager entityManager = _world.EntityManager;
        Entity goalEntity = _goalQuery.GetSingletonEntity();
        BoidsExperimentGoal goal = entityManager.GetComponentData<BoidsExperimentGoal>(goalEntity);

        EnsureMarker();
        SetMarkerVisible(true);
        UpdateMarker(goal.Position);
        HandleMouse(goalEntity, goal);
    }

    private bool TryBindExperimentWorld()
    {
        World world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
            return false;

        if (_world != world || !_queriesCreated)
        {
            DisposeQueries();
            _world = world;
            EntityManager entityManager = world.EntityManager;
            _goalQuery = entityManager.CreateEntityQuery(
                ComponentType.ReadWrite<BoidsExperimentGoal>(),
                ComponentType.ReadWrite<TargetData>());
            _generatorQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithPresent<FlowFieldGeneratorComponent>()
                .Build(entityManager);
            _queriesCreated = true;
        }

        return _goalQuery.CalculateEntityCount() == 1 &&
               _generatorQuery.CalculateEntityCount() == 1;
    }

    private void HandleMouse(Entity goalEntity, BoidsExperimentGoal goal)
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                _dragging = true;
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
            _dragging = false;

        if (!_dragging || !Mouse.current.leftButton.isPressed)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Camera camera = Camera.main;
        if (camera == null)
            return;

        Ray ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane ground = new Plane(Vector3.up, new Vector3(0f, goal.Position.y, 0f));
        if (!ground.Raycast(ray, out float distance))
            return;

        Vector3 position = ray.GetPoint(distance);
        SetGoalPosition(goalEntity, new Vector3(position.x, goal.Position.y, position.z));
    }

    private void SetGoalPosition(Entity goalEntity, Vector3 position)
    {
        EntityManager entityManager = _world.EntityManager;
        BoidsExperimentGoal goal = entityManager.GetComponentData<BoidsExperimentGoal>(goalEntity);
        if (math.lengthsq(goal.Position - (float3)position) < 0.01f)
            return;

        goal.Position = position;
        entityManager.SetComponentData(goalEntity, goal);

        TargetData target = entityManager.GetComponentData<TargetData>(goalEntity);
        target.Position = position;
        entityManager.SetComponentData(goalEntity, target);

        Entity generator = _generatorQuery.GetSingletonEntity();
        entityManager.SetComponentEnabled<FlowFieldGeneratorComponent>(generator, true);
        UpdateMarker(goal.Position);
    }

    private void EnsureMarker()
    {
        if (_marker != null)
            return;

        _marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _marker.name = "Runtime Goal Marker (drag me)";
        _marker.transform.localScale = new Vector3(3.5f, 0.18f, 3.5f);

        Collider collider = _marker.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        Renderer renderer = _marker.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (renderer != null && shader != null)
        {
            _markerMaterial = new Material(shader)
            {
                name = "Boids Experiment Goal Material",
                color = new Color(1f, 0.45f, 0.05f, 1f)
            };
            renderer.sharedMaterial = _markerMaterial;
        }
    }

    private void UpdateMarker(Unity.Mathematics.float3 position)
    {
        if (_marker == null)
            return;

        _marker.transform.position = new Vector3(position.x, position.y + 0.25f, position.z);
    }

    private void SetMarkerVisible(bool visible)
    {
        if (_marker != null && _marker.activeSelf != visible)
            _marker.SetActive(visible);
    }

    private void DisposeQueries()
    {
        if (!_queriesCreated)
            return;

        if (_world != null && _world.IsCreated)
        {
            _goalQuery.Dispose();
            _generatorQuery.Dispose();
        }

        _queriesCreated = false;
    }

    private void OnDestroy()
    {
        DisposeQueries();
        if (_marker != null)
            Destroy(_marker);
        if (_markerMaterial != null)
            Destroy(_markerMaterial);
        if (_instance == this)
            _instance = null;
    }
}
