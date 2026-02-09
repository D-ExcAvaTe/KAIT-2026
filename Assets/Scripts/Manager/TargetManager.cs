using System;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;

public class TargetManager : MonoBehaviour
{
    [SerializeField] private GameObject targetGO;

    private void OnEnable()
    {
        InputSystem.actions["Player/Attack"].performed += SetTargetPosition;
        InputSystem.actions.Enable();
    }

    private void OnDisable()
    {
        InputSystem.actions["Player/Attack"].performed -= SetTargetPosition;
        InputSystem.actions.Disable();
    }

    private void Start()
    {
        UpdateAgentTargetPositions();
    }

    private void SetTargetPosition(InputAction.CallbackContext context)
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        
        if (!Physics.Raycast(ray, out RaycastHit hit)) return;
        
        // Place the target a little higher off the ground
        targetGO.transform.position = new Vector3(hit.point.x, 1f, hit.point.z);

        UpdateAgentTargetPositions();
    }

    private void UpdateAgentTargetPositions()
    {
        EntityManager entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        EntityQuery entityQuery = new EntityQueryBuilder(Allocator.Temp).WithAll<DotsNavAgent>().Build(entityManager);

        NativeArray<Entity> entities = entityQuery.ToEntityArray(Allocator.Temp); 
        NativeArray<DotsNavAgent> navAgents = entityQuery.ToComponentDataArray<DotsNavAgent>(Allocator.Temp);
        for (int i = 0; i < navAgents.Length; i++)
        {
            DotsNavAgent navAgent = navAgents[i];
            navAgent.TargetPosition = targetGO.transform.position;
            navAgent.HasTarget = true;
            entityManager.SetComponentData(entities[i], navAgent);
        }
    }
}
