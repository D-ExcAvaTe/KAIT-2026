using System.Threading.Tasks;
using TMPro;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class FlowFieldGridManager : MonoBehaviour
{
    private EntityQuery _generatorQuery;
    private EntityQuery _gridQuery;

    private int2 _currentGridSize;

    [SerializeField] private TMP_Text gridSizeText;

    private async void Start()
    {
        double startTime = Time.realtimeSinceStartupAsDouble;
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;
        do
        {
            _generatorQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<GeneratorMarker>()
                .Build(em);
            _gridQuery = em.CreateEntityQuery(ComponentType.ReadOnly<GridSettings>());
            await Task.Yield();
        } while (_generatorQuery.IsEmptyIgnoreFilter || _gridQuery.IsEmptyIgnoreFilter);

        double endTime = Time.realtimeSinceStartupAsDouble;
        Debug.Log($"Found {_generatorQuery.CalculateEntityCount()} generator and grid entities in {(endTime - startTime) * 1000f:F2} ms");

        var gridEntity = _gridQuery.GetSingletonEntity();
        var gridData = em.GetComponentData<GridSettings>(gridEntity);
        _currentGridSize = gridData.Size;
        gridSizeText?.SetText($"Grid Size: {_currentGridSize.x} x {_currentGridSize.y}");
    }

    public void AddSize(int size)
    {
        int current = _currentGridSize.x;
        if (current < 0) current = 0;
        gridSizeText?.SetText($"Grid Size: {size + current} x {size + current}");

        _currentGridSize = new int2(size + current, size + current);
    }

    public void Apply()
    {
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;

        var generatorEntity = _generatorQuery.GetSingletonEntity();

        var gridEntity = _gridQuery.GetSingletonEntity();
        var gridEntityComponent = em.GetComponentData<GridEntity>(gridEntity);
        var gridData = em.GetComponentData<GridSettings>(gridEntity);

        gridData.Size = new int2(_currentGridSize.x, _currentGridSize.y);
        gridEntityComponent.IsGenerated = false;

        em.SetComponentData(gridEntity, gridData);
        em.SetComponentEnabled<FlowFieldGeneratorComponent>(generatorEntity, true);
        em.SetComponentData(gridEntity, gridEntityComponent);
    }
}
