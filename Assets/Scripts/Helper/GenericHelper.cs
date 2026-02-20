using Unity.Mathematics;

public static class GenericHelper
{
    public static float3 ScreenPointToRay(float2 point, ScreenData screen, CameraData camData)
    {
        float2 normalizedMousePos = new float2(
            point.x / screen.Size.x * 2f - 1f, 
            point.y / screen.Size.y * 2f - 1f 
        );
        
        float4 screenPos = new float4(normalizedMousePos.x, normalizedMousePos.y, 1, 1);
        float4 viewPos = math.mul(camData.InverseProjectionMatrix, screenPos);
        viewPos /= viewPos.w;
        float3 rayDir = math.normalize(math.mul(camData.IndexViewMatrix, new float4(viewPos.xyz, 0)).xyz);
        
        return rayDir;
    }
}