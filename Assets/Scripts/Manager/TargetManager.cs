using Authoring;
using TMPro;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class TargetManager : MonoSyncer<TargetData>
{
    [FormerlySerializedAs("targetGO")] [SerializeField] private GameObject m_targetGO;

    private Camera m_camera;

    private void OnEnable()
    {
        InputSystem.actions["Player/Attack"].performed += OnClick;
        InputSystem.actions.Enable();
    }

    private void OnDisable()
    {
        InputSystem.actions["Player/Attack"].performed -= OnClick;
        InputSystem.actions.Disable();
    }

    private void Start()
    {
        m_camera = Camera.main;
        // UpdateAgentTargetPositionAndEnablePathfinding();
    }

    private void OnClick(InputAction.CallbackContext context)
    {
        if (TryGetMouseWorldPosition(out Vector3 worldPos))
        {
            // Place the target a little higher off the ground
            m_targetGO.transform.position = new Vector3(worldPos.x, 1f, worldPos.z);
            SyncSingleton();
            
            // Raise event for system to update
            EventFlags.TargetUpdated.RaiseOneFrame();
            
            // UpdateAgentTargetPositionAndEnablePathfinding();
        }
    }

    private bool TryGetMouseWorldPosition(out Vector3 pos)
    {
        pos = Vector3.zero;
        Ray ray = m_camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        
        if (!Physics.Raycast(ray, out RaycastHit hit)) return false;
        
        pos = hit.point;
        return true;
    }

    protected override TargetData CreateComponentData()
    {
        return new TargetData()
        {
            Position = m_targetGO.transform.position
        };
    }

    private void UpdateAgentTargetPositionAndEnablePathfinding()
    {
        EntityManager entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        EntityQuery entityQuery = new EntityQueryBuilder(Allocator.Temp).WithAll<DotsNavAgent>().Build(entityManager);

        NativeArray<Entity> entities = entityQuery.ToEntityArray(Allocator.Temp);
        NativeArray<DotsNavAgent> navAgents = entityQuery.ToComponentDataArray<DotsNavAgent>(Allocator.Temp);

        for (int i = 0; i < navAgents.Length; i++)
        {
            DotsNavAgent navAgent = navAgents[i];
            navAgent.TargetPosition = m_targetGO.transform.position;
            
            navAgents[i] = navAgent;
            entityManager.SetComponentEnabled<Pathfinder>(entities[i], true);
        }
        entityQuery.CopyFromComponentDataArray(navAgents);
    }
}
