using Unity.Entities;
using Unity.Mathematics;

public struct AgentAuthoring : IComponentData
{
    public float2 pos,vel;
    public float hp;
    public int state;
}
