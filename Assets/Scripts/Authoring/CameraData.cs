using Unity.Entities;
using Unity.Mathematics;

public struct CameraData : IComponentData
{
    public float3 Position;
    public float3 Rotation;
    public float4x4 IndexViewMatrix;
    public float4x4 InverseProjectionMatrix;
}