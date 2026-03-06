using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class BenchmarkManager : MonoBehaviour
{
    public int AgentCount;
    public Vector2Int TargetPosition;

    private void OnEnable()
    {
        InputSystem.actions["Player/Jump"].performed += CreateConfigEntity;
        InputSystem.actions["Player/Reset"].performed += ReloadScene;
    }
    
    private void OnDisable()
    {
        InputSystem.actions["Player/Jump"].performed -= CreateConfigEntity;
        InputSystem.actions["Player/Reset"].performed -= ReloadScene;
    }

    private void CreateConfigEntity(InputAction.CallbackContext _)
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        var config = new BenchmarkConfig()
        {
            AgentCount = AgentCount,
            TargetPosition = new int2(TargetPosition.x, TargetPosition.y),
            ShouldGenerateFlowField = true,
        };
        
        EntityQuery query = em.CreateEntityQuery(typeof(BenchmarkConfig));
        if (query.HasSingleton<BenchmarkConfig>())
        {
            query.SetSingleton(config);
            return;
        }
        em.CreateSingleton(config);
    }

    private void ReloadScene(InputAction.CallbackContext _)
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

public struct BenchmarkConfig : IComponentData
{
    public int AgentCount;
    public int2 TargetPosition;
    public bool ShouldGenerateFlowField;
}
