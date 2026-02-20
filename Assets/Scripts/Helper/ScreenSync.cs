using Unity.Mathematics;
using UnityEngine;

public class ScreenSync : Syncer<ScreenData>
{
    protected override ScreenData CreateComponentData()
    {
        return new ScreenData()
        {
            Size = new int2(Screen.width, Screen.height),
        };
    }
    
    private void Start() { Sync(); }
}