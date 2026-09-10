using System.Threading.Tasks;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

public class FrameDataDebugger : MonoBehaviour
{
    [SerializeField] private DataEntryUI boidDataEntry;
    [SerializeField] private DataEntryUI flowFieldDataEntry;
    [SerializeField] private Button timeAllButton;

    private void OnEnable()
    {
        boidDataEntry.OnTimeButtonClick(async () => {
            await TimeBoidSystem();
        });

        flowFieldDataEntry.OnTimeButtonClick(async () => {
            await TimeFlowFieldSystem();
        });

        timeAllButton.onClick.AddListener(async () => {
            timeAllButton.interactable = false;

            await Task.WhenAll(TimeBoidSystem(), TimeFlowFieldSystem());

            timeAllButton.interactable = true;
        });
    }

    private void OnDisable()
    {
        timeAllButton.onClick.RemoveAllListeners();
        boidDataEntry.RemoveListeners();
        flowFieldDataEntry.RemoveListeners();
    }

    private async Task TimeBoidSystem()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        var query = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<FrameData>()
            .Build(em);

        var frameDataEntity = query.GetSingletonEntity();
        FrameData frameData = em.GetComponentData<FrameData>(frameDataEntity);

        if (frameData.ShouldRecordBoid) return;

        frameData.ShouldRecordBoid = true;
        em.SetComponentData(frameDataEntity, frameData);

        while (frameData.ShouldRecordBoid)
        {
            await Task.Yield();
            frameData = em.GetComponentData<FrameData>(frameDataEntity);
            boidDataEntry.SetAvg(frameData.AverageBoidExecutionTime);
            boidDataEntry.SetSD(frameData.BoidStandardDeviation);
            boidDataEntry.SetSampleSize(frameData.BoidLastFrameCount);
        }
    }

    private async Task TimeFlowFieldSystem()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        var query = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<FrameData>()
            .Build(em);

        var frameDataEntity = query.GetSingletonEntity();
        FrameData frameData = em.GetComponentData<FrameData>(frameDataEntity);

        if (frameData.ShouldRecordFlowField) return;

        frameData.ShouldRecordFlowField = true;
        em.SetComponentData(frameDataEntity, frameData);

        while (frameData.ShouldRecordFlowField)
        {
            await Task.Yield();
            flowFieldDataEntry.SetAvg(frameData.AverageFlowFieldExecutionTime);
            flowFieldDataEntry.SetSD(frameData.FlowFieldStandardDeviation);
            flowFieldDataEntry.SetSampleSize(frameData.FlowFieldLastFrameCount);
            frameData = em.GetComponentData<FrameData>(frameDataEntity);
        }
    }
}
